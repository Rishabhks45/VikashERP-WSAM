using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VikashERP.Infrastructure.Data;
using VikashERP.Domain.Entities;
using VikashERP.SharedKernel.Enums;
using VikashERP.SharedKernel.Common.Interfaces;
using VikashERP.SharedKernel.Settings;
using VikashERP.Application.Features.Users.DTOs;
using VikashERP.Application.Features.Users.Validators;
using VikashERP.Application.Interfaces;
using VikashERP.SharedKernel.Extensions;

namespace VikashERP.API.Controllers;

[Route("api/users")]
[ApiController]
public class UsersController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly IEncryptionService _encryptionService;
    private readonly Microsoft.Extensions.Options.IOptions<EncryptionSettings> _options;
    private readonly ISharedRepository _sharedRepository;
    private readonly CreateUserAccountDtoValidator _createUserValidator;
    private readonly UpdateUserAccountDtoValidator _updateUserValidator;

    public UsersController(
        ApplicationDbContext context,
        IEncryptionService encryptionService,
        Microsoft.Extensions.Options.IOptions<EncryptionSettings> options,
        ISharedRepository sharedRepository,
        CreateUserAccountDtoValidator createUserValidator,
        UpdateUserAccountDtoValidator updateUserValidator)
    {
        _context = context;
        _encryptionService = encryptionService;
        _options = options;
        _sharedRepository = sharedRepository;
        _createUserValidator = createUserValidator;
        _updateUserValidator = updateUserValidator;
    }

    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] bool includeCustomers = true, CancellationToken cancellationToken = default)
    {
        var query = _context.Users.AsQueryable();
        if (!includeCustomers)
        {
            query = query.Where(u => u.Role != UserRole.Customer);
        }

        var users = await query
            .OrderBy(u => u.Email)
            .Select(u => new UserAccountDto
            {
                Id = u.Id,
                FirstName = u.FirstName,
                LastName = u.LastName,
                Email = u.Email,
                Role = u.Role.ToFriendlyName(),
                ProfilePictureUrl = u.ProfilePictureUrl,
                CreatedAt = u.CreatedAt,
                UpdatedAt = u.UpdatedAt,
                IsActive = u.IsActive,
                IsAdmin = u.IsAdmin || u.Role == UserRole.SuperAdmin,
                LastLoginAt = u.LastLoginAt
            })
            .ToListAsync(cancellationToken);

        return Ok(users);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateUserAccountDto dto, CancellationToken cancellationToken)
    {
        var validationResult = await _createUserValidator.ValidateAsync(dto, cancellationToken);
        if (!validationResult.IsValid)
        {
            return BadRequest(new { Message = string.Join("; ", validationResult.Errors.Select(e => e.ErrorMessage)) });
        }

        var exists = await _context.Users.AnyAsync(u => u.Email.ToLower() == dto.Email.Trim().ToLower(), cancellationToken);
        if (exists)
            return BadRequest(new { Message = "A user with this email address already exists." });

        var role = UserRoleExtensions.FromString(dto.Role) ?? UserRole.Employee;
        var plainPassword = dto.Password;
        if (string.IsNullOrWhiteSpace(plainPassword))
        {
            if (role != UserRole.Customer)
                return BadRequest(new { Message = "Password is required." });

            plainPassword = _encryptionService.GenerateTemporaryPassword();
        }

        var encryptedPassword = await _encryptionService.EncryptAsync(plainPassword, _options.Value.MasterKey);

        var user = new User
        {
            Id = Guid.NewGuid(),
            FirstName = dto.FirstName.Trim(),
            LastName = dto.LastName.Trim(),
            Email = dto.Email.Trim().ToLowerInvariant(),
            PasswordHash = encryptedPassword,
            Role = role,
            IsAdmin = role == UserRole.SuperAdmin,
            ProfilePictureUrl = dto.ProfilePictureUrl,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = User.GetAuthenticatedUserId(),
            IsActive = dto.IsActive
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync(cancellationToken);

        if (role == UserRole.Customer)
        {
            await LinkCustomerPortalAsync(user, cancellationToken);
            await _sharedRepository.SendWelcomeEmailAsync(
                user.Email,
                $"{user.FirstName} {user.LastName}".Trim(),
                plainPassword,
                cancellationToken);
        }

        return Ok();
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var user = await _context.Users.FindAsync(new object[] { id }, cancellationToken);
        if (user is null) return NotFound();

        return Ok(new UserAccountDto
        {
            Id = user.Id,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Email = user.Email,
            Role = user.Role.ToFriendlyName(),
            ProfilePictureUrl = user.ProfilePictureUrl,
            CreatedAt = user.CreatedAt,
            UpdatedAt = user.UpdatedAt,
            IsActive = user.IsActive,
            IsAdmin = user.IsAdmin || user.Role == UserRole.SuperAdmin,
            LastLoginAt = user.LastLoginAt
        });
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateUserAccountDto dto, CancellationToken cancellationToken)
    {
        var validationResult = await _updateUserValidator.ValidateAsync(dto, cancellationToken);
        if (!validationResult.IsValid)
        {
            return BadRequest(new { Message = string.Join("; ", validationResult.Errors.Select(e => e.ErrorMessage)) });
        }

        var user = await _context.Users.FindAsync(new object[] { id }, cancellationToken);
        if (user is null)
            return NotFound();

        var role = UserRoleExtensions.FromString(dto.Role) ?? UserRole.Employee;
        if ((user.IsAdmin || user.Role == UserRole.SuperAdmin) && (User.GetAuthenticatedUserId() != id || role != user.Role || !dto.IsActive))
            return BadRequest(new { Message = "Admin accounts cannot be modified." });

        var exists = await _context.Users.AnyAsync(u => u.Email.ToLower() == dto.Email.Trim().ToLower() && u.Id != id, cancellationToken);
        if (exists)
            return BadRequest(new { Message = "A user with this email address already exists." });

        user.FirstName = dto.FirstName.Trim();
        user.LastName = dto.LastName.Trim();
        user.Email = dto.Email.Trim().ToLowerInvariant();
        user.Role = role;
        if (!string.IsNullOrEmpty(dto.ProfilePictureUrl) && dto.ProfilePictureUrl.StartsWith("data:image"))
        {
            try
            {
                var base64Data = dto.ProfilePictureUrl.Substring(dto.ProfilePictureUrl.IndexOf(",") + 1);
                var imageBytes = Convert.FromBase64String(base64Data);
                
                var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "profiles");
                if (!Directory.Exists(uploadsFolder))
                {
                    Directory.CreateDirectory(uploadsFolder);
                }
                
                var fileName = $"{Guid.NewGuid()}.jpg";
                var filePath = Path.Combine(uploadsFolder, fileName);
                
                await System.IO.File.WriteAllBytesAsync(filePath, imageBytes, cancellationToken);
                
                user.ProfilePictureUrl = $"/uploads/profiles/{fileName}";
            }
            catch
            {
                user.ProfilePictureUrl = null;
            }
        }
        else if (!string.IsNullOrEmpty(dto.ProfilePictureUrl))
        {
            user.ProfilePictureUrl = dto.ProfilePictureUrl;
        }
        else
        {
            user.ProfilePictureUrl = null;
        }
        user.IsActive = dto.IsActive;
        user.UpdatedAt = DateTime.UtcNow;
        user.UpdatedBy = User.GetAuthenticatedUserId();

        if (!string.IsNullOrWhiteSpace(dto.Password))
        {
            user.PasswordHash = await _encryptionService.EncryptAsync(dto.Password, _options.Value.MasterKey);
        }

        await _context.SaveChangesAsync(cancellationToken);
        return Ok();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var user = await _context.Users.FindAsync(new object[] { id }, cancellationToken);
        if (user is null)
            return NotFound();

        if (user.IsAdmin || user.Role == UserRole.SuperAdmin)
            return BadRequest(new { Message = "Admin accounts cannot be deleted." });

        _context.Users.Remove(user);
        await _context.SaveChangesAsync(cancellationToken);
        return Ok();
    }

    private async Task LinkCustomerPortalAsync(User user, CancellationToken cancellationToken)
    {
        var hasUserMapping = await _context.UserCustomerMappings
            .AnyAsync(m => m.UserId == user.Id && m.IsActive, cancellationToken);
        if (hasUserMapping)
            return;

        var customer = await _context.Customers
            .FirstOrDefaultAsync(
                c => c.Email != null && c.Email.ToLower() == user.Email.ToLower(),
                cancellationToken);

        if (customer is null)
            return;

        var customerAlreadyLinked = await _context.UserCustomerMappings
            .AnyAsync(m => m.CustomerId == customer.Id && m.IsActive, cancellationToken);
        if (customerAlreadyLinked)
            return;

        _context.UserCustomerMappings.Add(new UserCustomerMapping
        {
            UserId = user.Id,
            CustomerId = customer.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = User.GetAuthenticatedUserId()
        });
        await _context.SaveChangesAsync(cancellationToken);
    }
}
