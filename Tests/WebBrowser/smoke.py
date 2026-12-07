"""Smoke test the static WebAssembly site without contacting or mutating an API.

Usage: python smoke.py http://127.0.0.1:5090 /usr/bin/chromium
Requires playwright and an installed Chromium. Serve the published wwwroot
with history fallback for navigation requests.
"""
import json
import sys
from urllib.parse import urlparse

from playwright.sync_api import expect, sync_playwright

base = sys.argv[1].rstrip("/")
assert urlparse(base).hostname in ("localhost", "127.0.0.1", "::1"), "Run against an isolated local site only."
browser_path = sys.argv[2] if len(sys.argv) > 2 else None
checks = []
unhandled = []
api_mutations = []

with sync_playwright() as pw:
    browser = pw.chromium.launch(executable_path=browser_path, args=["--no-sandbox"])
    ctx = browser.new_context(viewport={"width": 1440, "height": 850})

    def isolate(route):
        req = route.request
        if urlparse(req.url).netloc != urlparse(base).netloc:
            return route.abort()
        if urlparse(req.url).path.startswith("/api/"):
            if req.method not in ("GET", "HEAD"):
                api_mutations.append(req.method)
            return route.abort()
        return route.continue_()

    ctx.route("**/*", isolate)
    splash = ctx.new_page()
    splash.route("**/_framework/blazor.webassembly.js", lambda route: route.abort())
    splash.goto(base + "/")
    expect(splash.get_by_role("status")).to_contain_text("Starting the ERP workspace")
    expect(splash.get_by_role("img", name="Vikash Iron & Steel")).to_be_visible()
    track = splash.locator(".erp-startup-track")
    expect(track).to_be_visible()
    assert abs((track.bounding_box()["x"] + track.bounding_box()["width"] / 2) - 720) < 2
    assert track.locator("span").evaluate("e => getComputedStyle(e).animationName") == "erp-startup-slide"
    splash.emulate_media(reduced_motion="reduce")
    assert track.locator("span").evaluate("e => getComputedStyle(e).animationName") == "none"
    splash.set_viewport_size({"width": 360, "height": 740})
    splash.evaluate("localStorage.setItem('vikash-dark-mode', 'true')")
    splash.reload()
    expect(splash.locator(".erp-startup-logo--dark")).to_be_visible()
    expect(splash.locator(".erp-startup-logo--light")).to_be_hidden()
    assert splash.evaluate("document.documentElement.scrollWidth === innerWidth")
    splash.evaluate("localStorage.removeItem('vikash-dark-mode')")
    splash.close()
    checks.append("Branded startup loader centers on desktop and mobile, follows dark mode and reduced motion")

    page = ctx.new_page()
    page.on("pageerror", lambda error: unhandled.append(str(error)))
    page.goto(base + "/login")
    expect(page.get_by_role("heading", level=1)).to_be_visible(timeout=30_000)
    expect(page.locator("#login-email")).to_be_visible()
    expect(page.locator("input[type=password]")).to_be_visible()
    checks.append("Static WASM boot and direct /login load")

    submit = page.get_by_role("button", name="Sign in")
    if submit.count() == 0:
        submit = page.locator("button[type=submit]")
    bg = submit.evaluate("e => getComputedStyle(e).backgroundColor")
    assert bg not in ("rgba(0, 0, 0, 0)", "transparent"), "Legacy CSS obscures the login action style"
    assert page.locator("#login-email").evaluate("e => parseFloat(getComputedStyle(e.closest('form').parentElement).paddingLeft)") >= 20
    checks.append("Login card spacing and filled sign-in button")
    submit.click()
    expect(page.locator(".validation-message").first).to_be_visible()
    checks.append("Empty login validated before API request")

    page.get_by_role("link", name="Forgot password").click()
    expect(page.locator("input[type=email]")).to_be_visible()
    checks.append("Forgot password navigation and email field")

    page.goto(base + "/reset-password")
    expect(page.get_by_role("heading", level=1)).to_be_visible(timeout=30_000)
    expect(page.get_by_text("Reset token is missing", exact=False).first).to_be_visible()
    checks.append("Missing reset token is explained without submitting")

    page.goto(base + "/products")
    expect(page).to_have_url(base + "/login", timeout=30_000)
    checks.append("Anonymous direct /products redirects to login")

    page.set_viewport_size({"width": 360, "height": 780})
    expect(page.locator("#login-email")).to_be_visible()
    assert page.evaluate("document.documentElement.scrollWidth <= window.innerWidth"), "Mobile horizontal page overflow"
    page.get_by_role("button", name="Dark mode").click()
    expect(page.locator("html")).to_have_class("dark mud-theme-dark")
    page.reload()
    expect(page.locator("html")).to_have_class("dark mud-theme-dark")
    checks.append("Mobile login fits viewport and dark theme survives reload")

    page.goto(base + "/a-route-that-does-not-exist")
    expect(page.get_by_role("heading", name="Page not found")).to_be_visible(timeout=30_000)
    checks.append("Unknown deep link renders the not-found page")

    assert not api_mutations, "Unexpected API writes"
    assert not unhandled, f"Unhandled JavaScript errors: {unhandled}"
    browser.close()

print(json.dumps(checks, indent=2))
