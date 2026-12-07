using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VikashERP.Application.Features.Customers.DTOs;
using VikashERP.Application.Features.Customers.Validators;
using VikashERP.Application.Interfaces;
using VikashERP.Domain.Entities;
using VikashERP.Infrastructure.Data;
using VikashERP.SharedKernel.Common.Interfaces;
using VikashERP.SharedKernel.Enums;
using VikashERP.SharedKernel.Settings;
using VikashERP.SharedKernel.Extensions;
using Microsoft.AspNetCore.Authorization;
using QuestPDF.Fluent;

namespace VikashERP.API.Controllers;

[Route("api/customers")]
[ApiController]
public class CustomersController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly ICustomerRepository _customerRepository;
    private readonly IEncryptionService _encryptionService;
    private readonly Microsoft.Extensions.Options.IOptions<EncryptionSettings> _encryptionOptions;
    private readonly ISharedRepository _sharedRepository;
    private readonly CreateCustomerDtoValidator _createValidator;
    private readonly UpdateCustomerDtoValidator _updateValidator;
    private readonly UpdateCustomerShopDtoValidator _shopUpdateValidator;

    public CustomersController(
        ApplicationDbContext context,
        ICustomerRepository customerRepository,
        IEncryptionService encryptionService,
        Microsoft.Extensions.Options.IOptions<EncryptionSettings> encryptionOptions,
        ISharedRepository sharedRepository,
        CreateCustomerDtoValidator createValidator,
        UpdateCustomerDtoValidator updateValidator,
        UpdateCustomerShopDtoValidator shopUpdateValidator)
    {
        _context = context;
        _customerRepository = customerRepository;
        _encryptionService = encryptionService;
        _encryptionOptions = encryptionOptions;
        _sharedRepository = sharedRepository;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _shopUpdateValidator = shopUpdateValidator;
    }

    [HttpGet]
    
    [AllowAnonymous]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        try
        {
            var customers = await _context.Customers.OrderByDescending(c => c.CreatedAt).ToListAsync(cancellationToken); 
            var dtos = customers.Select(c => MapToListDto(c)).ToList();
            return Ok(dtos);
        }
        catch (Exception ex)
        {
            System.IO.File.WriteAllText("api_error_log.txt", ex.ToString());
            return StatusCode(500, ex.Message);
        }
    }

    [HttpGet("me")]
    public async Task<IActionResult> GetMyProfile(CancellationToken cancellationToken)
    {
        var customer = await ResolveCustomerAsync(cancellationToken);
        if (customer is null)
            return NotFound(new { Message = "No customer profile linked to this account." });

        return Ok(MapToListDto(customer));
    }

    [HttpPut("me")]
    public async Task<IActionResult> UpdateMyProfile([FromBody] UpdateCustomerShopDto dto, CancellationToken cancellationToken)
    {
        var validationResult = await _shopUpdateValidator.ValidateAsync(dto, cancellationToken);
        if (!validationResult.IsValid)
            return BadRequest(new { Message = string.Join("; ", validationResult.Errors.Select(e => e.ErrorMessage)) });

        var customer = await ResolveCustomerAsync(cancellationToken, dto);
        if (customer is null)
            return NotFound(new { Message = "No customer profile linked to this account." });

        var paymentMode = CustomerPaymentModeExtensions.FromString(dto.DefaultPaymentMode) ?? CustomerPaymentMode.Account;

        customer.CompanyName = NullIfWhiteSpace(dto.CompanyName);
        customer.Phone = dto.Phone.Trim();
        customer.Email = NullIfWhiteSpace(dto.Email);
        customer.Gstin = NullIfWhiteSpace(dto.Gstin);
        customer.Address = NullIfWhiteSpace(dto.Address);
        customer.DefaultPaymentMode = paymentMode;

        await _context.SaveChangesAsync(cancellationToken);
        return Ok(MapToListDto(customer));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var customer = await _context.Customers.Where(c => c.Id == id).FirstOrDefaultAsync(cancellationToken);

        if (customer is null)
            return NotFound();

        return Ok(MapToListDto(customer));
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateCustomerDto dto, CancellationToken cancellationToken)
    {
        var validationResult = await _createValidator.ValidateAsync(dto, cancellationToken);
        if (!validationResult.IsValid)
            return BadRequest(new { Message = string.Join("; ", validationResult.Errors.Select(e => e.ErrorMessage)) });

        var paymentMode = CustomerPaymentModeExtensions.FromString(dto.DefaultPaymentMode) ?? CustomerPaymentMode.Account;
        var accountNumber = await _customerRepository.GenerateAccountNumberAsync(cancellationToken);

        var customer = new Customer
        {
            Id = Guid.NewGuid(),
            AccountNumber = accountNumber,
            FirstName = dto.FirstName.Trim(),
            LastName = dto.LastName.Trim(),
            CompanyName = NullIfWhiteSpace(dto.CompanyName),
            Phone = dto.Phone.Trim(),
            Email = NullIfWhiteSpace(dto.Email),
            Gstin = NullIfWhiteSpace(dto.Gstin),
            Address = NullIfWhiteSpace(dto.Address),
            DefaultPaymentMode = paymentMode,
            CreditLimit = dto.CreditLimit,
            DefaultFreightRate = dto.DefaultFreightRate,
            CurrentBalance = 0,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = User.GetAuthenticatedUserId()
        };

        _context.Customers.Add(customer);
        await _context.SaveChangesAsync(cancellationToken);

        var welcomeEmailSent = await TryProvisionCustomerPortalAsync(customer, cancellationToken);

        return Ok(new
        {
            Customer = MapToListDto(customer),
            PortalAccessCreated = welcomeEmailSent,
            WelcomeEmailSent = welcomeEmailSent
        });
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateCustomerDto dto, CancellationToken cancellationToken)
    {
        var validationResult = await _updateValidator.ValidateAsync(dto, cancellationToken);
        if (!validationResult.IsValid)
            return BadRequest(new { Message = string.Join("; ", validationResult.Errors.Select(e => e.ErrorMessage)) });

        var customer = await _context.Customers.FindAsync([id], cancellationToken);
        if (customer is null)
            return NotFound();

        var paymentMode = CustomerPaymentModeExtensions.FromString(dto.DefaultPaymentMode) ?? CustomerPaymentMode.Account;

        customer.FirstName = dto.FirstName.Trim();
        customer.LastName = dto.LastName.Trim();
        customer.CompanyName = NullIfWhiteSpace(dto.CompanyName);
        customer.Phone = dto.Phone.Trim();
        customer.Email = NullIfWhiteSpace(dto.Email);
        customer.Gstin = NullIfWhiteSpace(dto.Gstin);
        customer.Address = NullIfWhiteSpace(dto.Address);
        customer.DefaultPaymentMode = paymentMode;
        customer.CreditLimit = dto.CreditLimit;
        customer.DefaultFreightRate = dto.DefaultFreightRate;
        customer.UpdatedAt = DateTime.UtcNow;
        customer.UpdatedBy = User.GetAuthenticatedUserId();

        await _context.SaveChangesAsync(cancellationToken);
        return Ok(MapToListDto(customer));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var customer = await _context.Customers.FindAsync([id], cancellationToken);
        if (customer is null)
            return NotFound();

        var hasInvoices = await _context.Invoices.AnyAsync(i => i.CustomerId == id, cancellationToken);
        if (hasInvoices)
            return BadRequest(new { Message = "Cannot delete a customer with existing invoices." });

        _context.Customers.Remove(customer);
        await _context.SaveChangesAsync(cancellationToken);
        return Ok();
    }

    private static CustomerListDto MapToListDto(Customer customer) => new()
    {
        Id = customer.Id,
        AccountNumber = customer.AccountNumber,
        FirstName = customer.FirstName,
        LastName = customer.LastName,
        CompanyName = customer.CompanyName,
        Phone = customer.Phone,
        Email = customer.Email,
        Gstin = customer.Gstin,
        Address = customer.Address,
        DefaultPaymentMode = customer.DefaultPaymentMode.ToFriendlyName(),
        CreditLimit = customer.CreditLimit,
        CurrentBalance = customer.CurrentBalance,
        DefaultFreightRate = customer.DefaultFreightRate,
        CreatedAt = customer.CreatedAt,
        UpdatedAt = customer.UpdatedAt
    };

    private static string? NullIfWhiteSpace(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private Guid? GetCustomerIdFromClaim()
    {
        var claim = User.FindFirst("customer_id")?.Value;
        return Guid.TryParse(claim, out var id) ? id : null;
    }

    private async Task<Customer?> ResolveCustomerAsync(
        CancellationToken cancellationToken,
        UpdateCustomerShopDto? shopDto = null)
    {
        var customerId = GetCustomerIdFromClaim();
        if (customerId.HasValue)
        {
            return await _context.Customers.FindAsync([customerId.Value], cancellationToken);
        }

        var userId = User.GetAuthenticatedUserId();
        if (userId is null)
            return null;

        var mapping = await _context.UserCustomerMappings
            .Include(m => m.Customer)
            .FirstOrDefaultAsync(m => m.UserId == userId.Value && m.IsActive, cancellationToken);

        if (mapping?.Customer is not null)
            return mapping.Customer;

        var user = await _context.Users.FindAsync([userId.Value], cancellationToken);
        if (user is null || user.Role != UserRole.Customer)
            return null;

        var accountNumber = await _customerRepository.GenerateAccountNumberAsync(cancellationToken);
        var paymentMode = shopDto is not null
            ? CustomerPaymentModeExtensions.FromString(shopDto.DefaultPaymentMode) ?? CustomerPaymentMode.Account
            : CustomerPaymentMode.Account;

        var customer = new Customer
        {
            Id = Guid.NewGuid(),
            AccountNumber = accountNumber,
            FirstName = user.FirstName,
            LastName = user.LastName,
            CompanyName = NullIfWhiteSpace(shopDto?.CompanyName),
            Phone = shopDto?.Phone.Trim() ?? string.Empty,
            Email = NullIfWhiteSpace(shopDto?.Email) ?? user.Email,
            Gstin = NullIfWhiteSpace(shopDto?.Gstin),
            Address = NullIfWhiteSpace(shopDto?.Address),
            DefaultPaymentMode = paymentMode,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = userId
        };

        _context.Customers.Add(customer);
        await _context.SaveChangesAsync(cancellationToken);

        _context.UserCustomerMappings.Add(new UserCustomerMapping
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            CustomerId = customer.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = userId
        });
        await _context.SaveChangesAsync(cancellationToken);

        return customer;
    }

    private async Task<bool> TryProvisionCustomerPortalAsync(Customer customer, CancellationToken cancellationToken)
    {
        var email = customer.Email?.Trim();
        if (string.IsNullOrWhiteSpace(email))
            return false;

        email = email.ToLowerInvariant();
        var userName = customer.FullName;

        var existingUser = await _context.Users
            .FirstOrDefaultAsync(u => u.Email.ToLower() == email, cancellationToken);

        if (existingUser is not null)
        {
            if (existingUser.Role != UserRole.Customer)
                return false;

            var userAlreadyMapped = await _context.UserCustomerMappings
                .AnyAsync(m => m.UserId == existingUser.Id && m.IsActive, cancellationToken);
            if (userAlreadyMapped)
                return false;

            var customerAlreadyMapped = await _context.UserCustomerMappings
                .AnyAsync(m => m.CustomerId == customer.Id && m.IsActive, cancellationToken);
            if (customerAlreadyMapped)
                return false;

            _context.UserCustomerMappings.Add(new UserCustomerMapping
            {
                Id = Guid.NewGuid(),
                UserId = existingUser.Id,
                CustomerId = customer.Id,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            });
            await _context.SaveChangesAsync(cancellationToken);
            return false;
        }

        var plainPassword = _encryptionService.GenerateTemporaryPassword();
        var encryptedPassword = await _encryptionService.EncryptAsync(
            plainPassword,
            _encryptionOptions.Value.MasterKey);

        var user = new User
        {
            Id = Guid.NewGuid(),
            FirstName = customer.FirstName,
            LastName = customer.LastName,
            Email = email,
            PasswordHash = encryptedPassword,
            Role = UserRole.Customer,
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync(cancellationToken);

        _context.UserCustomerMappings.Add(new UserCustomerMapping
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            CustomerId = customer.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        });
        await _context.SaveChangesAsync(cancellationToken);

        return await _sharedRepository.SendWelcomeEmailAsync(email, userName, plainPassword, cancellationToken);
    }

    [HttpPost("payments")]
    public async Task<IActionResult> RecordPayment([FromBody] CreateCustomerPaymentDto dto, CancellationToken cancellationToken)
    {
        if (dto.Amount <= 0)
            return BadRequest(new { Message = "Amount must be greater than zero." });

        using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var customer = await _context.Customers.FindAsync(new object[] { dto.CustomerId }, cancellationToken);
            if (customer is null)
                return NotFound(new { Message = "Customer not found." });

            // Create ledger entry
            var ledgerEntry = new CustomerLedger
            {
                Id = Guid.NewGuid(),
                CustomerId = dto.CustomerId,
                TransactionDate = DateTime.SpecifyKind(dto.PaymentDate, DateTimeKind.Utc),
                TransactionType = "Payment",
                Debit = 0,
                Credit = dto.Amount,
                RunningBalance = customer.CurrentBalance - dto.Amount,
                Remarks = $"[PaymentMode: {dto.PaymentMode}] {dto.Remarks}",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = User.GetAuthenticatedUserId()
            };

            // Update customer balance (reducing outstanding dues)
            customer.CurrentBalance -= dto.Amount;
            customer.UpdatedAt = DateTime.UtcNow;
            customer.UpdatedBy = User.GetAuthenticatedUserId();

            _context.CustomerLedgers.Add(ledgerEntry);
            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return Ok(new CustomerPaymentResponseDto
            {
                LedgerEntryId = ledgerEntry.Id,
                CustomerId = customer.Id,
                RemainingBalance = customer.CurrentBalance
            });
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(cancellationToken);
            return StatusCode(500, new { Message = ex.Message });
        }
    }

    [HttpGet("payments/recent")]
    public async Task<ActionResult<IEnumerable<RecentCustomerPaymentDto>>> GetRecentPayments(CancellationToken cancellationToken)
    {
        try
        {
            var payments = await _context.CustomerLedgers
                .Include(l => l.Customer)
                .Where(l => !l.IsDeleted && l.TransactionType == "Payment" && l.ReferenceId == null)
                .OrderByDescending(l => l.TransactionDate)
                .Take(100)
                .ToListAsync(cancellationToken);

            var dtos = payments.Select(l =>
            {
                var remarks = l.Remarks ?? "";
                var paymentMode = ExtractPaymentMode(ref remarks);

                return new RecentCustomerPaymentDto
                {
                    Id = l.Id,
                    CustomerId = l.CustomerId,
                    CustomerName = l.Customer != null
                        ? (l.Customer.CompanyName ?? $"{l.Customer.FirstName} {l.Customer.LastName}".Trim())
                        : "Unknown Customer",
                    TransactionDate = l.TransactionDate,
                    Amount = l.Credit,
                    PaymentMode = paymentMode,
                    Remarks = remarks
                };
            }).ToList();

            return Ok(dtos);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { Message = ex.Message });
        }
    }

    [HttpGet("{id:guid}/ledger")]
    public async Task<IActionResult> GetCustomerLedger(
        Guid id,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        CancellationToken cancellationToken)
    {
        try
        {
            var query = _context.CustomerLedgers
                .Where(l => l.CustomerId == id && !l.IsDeleted)
                .OrderBy(l => l.TransactionDate)
                .AsQueryable();

            if (fromDate.HasValue)
            {
                var utcFrom = DateTime.SpecifyKind(fromDate.Value.Date, DateTimeKind.Utc);
                query = query.Where(l => l.TransactionDate >= utcFrom);
            }

            if (toDate.HasValue)
            {
                var utcTo = DateTime.SpecifyKind(toDate.Value.Date.AddDays(1).AddTicks(-1), DateTimeKind.Utc);
                query = query.Where(l => l.TransactionDate <= utcTo);
            }

            var entries = await query.ToListAsync(cancellationToken);

            var result = entries.Select(l => new
            {
                l.Id,
                l.CustomerId,
                l.TransactionDate,
                l.TransactionType,
                l.Debit,
                l.Credit,
                l.RunningBalance,
                l.Remarks
            }).ToList();

            return Ok(result);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { Message = ex.Message });
        }
    }

    [HttpGet("{id:guid}/ledger/pdf")]
    [AllowAnonymous]
    public async Task<IActionResult> GetCustomerLedgerPdf(
        Guid id,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        CancellationToken cancellationToken)
    {
        try
        {
            var customer = await _context.Customers.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
            if (customer == null) return NotFound("Customer not found.");

            var query = _context.CustomerLedgers
                .Where(l => l.CustomerId == id && !l.IsDeleted)
                .OrderBy(l => l.TransactionDate)
                .AsQueryable();

            if (fromDate.HasValue)
            {
                var utcFrom = DateTime.SpecifyKind(fromDate.Value.Date, DateTimeKind.Utc);
                query = query.Where(l => l.TransactionDate >= utcFrom);
            }

            if (toDate.HasValue)
            {
                var utcTo = DateTime.SpecifyKind(toDate.Value.Date.AddDays(1).AddTicks(-1), DateTimeKind.Utc);
                query = query.Where(l => l.TransactionDate <= utcTo);
            }

            var entries = await query.ToListAsync(cancellationToken);

            var document = new VikashERP.Application.Features.Customers.Documents.LedgerDocument(customer, entries, fromDate, toDate);
            var pdfBytes = document.GeneratePdf();

            var filename = $"Ledger_{customer.CompanyName ?? customer.FirstName}.pdf";
            return File(pdfBytes, "application/pdf", filename);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { Message = ex.Message });
        }
    }

    private static string ExtractPaymentMode(ref string remarks)
    {
        foreach (var prefix in new[] { "[PaymentMode: ", "[Mode: " })
        {
            var start = remarks.IndexOf(prefix, StringComparison.OrdinalIgnoreCase);
            if (start < 0)
                continue;

            var valueStart = start + prefix.Length;
            var end = remarks.IndexOf(']', valueStart);
            if (end <= valueStart)
                continue;

            var mode = remarks.Substring(valueStart, end - valueStart).Trim();
            remarks = (remarks[..start] + remarks[(end + 1)..]).Trim();
            return string.IsNullOrEmpty(mode) ? "N/A" : mode;
        }

        return "N/A";
    }
}


