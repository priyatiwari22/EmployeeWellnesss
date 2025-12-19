using EmployeeWellness.Application.Commands.CreateUser;
using EmployeeWellness.Domain.DTOs.Common;
using EmployeeWellness.Domain.DTOs.Requests;
using EmployeeWellness.Domain.DTOs.Responses;
using EmployeeWellness.Infrastructure.Persistence.Repositories.Interfaces;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeWellness.API.Controllers;

[ApiController]
[Route("api/users")]
[Produces("application/json")]
public class UserController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly IUserRepository _userRepository;
    private readonly ILogger<UserController> _logger;

    public UserController(
        IMediator mediator,
        IUserRepository userRepository,
        ILogger<UserController> logger)
    {
        _mediator = mediator;
        _userRepository = userRepository;
        _logger = logger;
    }

    /// <summary>
    /// Gets all users.
    /// Access: Admin only
    /// </summary>
    /// <param name="requestingUserId">The requesting user ID</param>
    /// <returns>List of all users</returns>
    /// <response code="200">Users retrieved successfully</response>
    /// <response code="403">Access denied - Admin role required</response>
    /// <response code="404">Requesting user not found</response>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<List<UserResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetUsers([FromQuery] Guid requestingUserId)
    {
        // Check requesting user exists
        var requestingUser = await _userRepository.GetWithRolesAsync(requestingUserId);
        if (requestingUser == null)
        {
            return NotFound(ApiResponse<object>.Fail($"User with ID '{requestingUserId}' not found."));
        }

        // Only Admin can get all users
        if (!requestingUser.IsAdmin())
        {
            _logger.LogWarning("User {UserId} denied access to GetUsers - Admin role required", requestingUserId);
            return StatusCode(StatusCodes.Status403Forbidden,
                ApiResponse<object>.Fail("Access denied. Only Admin users can view all users."));
        }

        _logger.LogInformation("Admin {UserId} retrieving all users", requestingUserId);

        var users = await _userRepository.GetAllAsync();
        var userResponses = new List<UserResponse>();

        foreach (var user in users)
        {
            var userWithRoles = await _userRepository.GetWithRolesAsync(user.Id);
            userResponses.Add(new UserResponse
            {
                Id = user.Id,
                Username = user.Username,
                Email = user.Email,
                FirstName = user.FirstName,
                LastName = user.LastName,
                IsActive = user.IsActive,
                CreatedAt = user.CreatedAt,
                Roles = userWithRoles?.UserRoles.Select(ur => ur.Role.Name).ToList() ?? new List<string>()
            });
        }

        return Ok(ApiResponse<List<UserResponse>>.Ok(userResponses, "Users retrieved successfully."));
    }

    /// <summary>
    /// Creates a new user.
    /// Access: Admin only
    /// </summary>
    /// <param name="request">User details with admin user ID</param>
    /// <returns>The created user details</returns>
    /// <response code="201">User created successfully</response>
    /// <response code="400">Invalid request data or username/email already exists</response>
    /// <response code="403">Access denied - Admin role required</response>
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<UserResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CreateUser([FromBody] CreateUserWithAdminRequest request)
    {
        // Check admin access
        var adminUser = await _userRepository.GetWithRolesAsync(request.AdminUserId);
        if (adminUser == null)
        {
            return NotFound(ApiResponse<object>.Fail($"Admin user with ID '{request.AdminUserId}' not found."));
        }

        if (!adminUser.IsAdmin())
        {
            _logger.LogWarning("User {UserId} denied access to CreateUser - Admin role required", request.AdminUserId);
            return StatusCode(StatusCodes.Status403Forbidden,
                ApiResponse<object>.Fail("Access denied. Only Admin users can create users."));
        }

        _logger.LogInformation("Admin {AdminId} creating new user: {Username}", request.AdminUserId, request.Username);

        var command = new CreateUserCommand(
            request.Username,
            request.Email,
            request.Password,
            request.FirstName,
            request.LastName,
            request.RoleName
        );

        var result = await _mediator.Send(command);

        if (result.IsFailure)
        {
            return BadRequest(ApiResponse<object>.Fail(result.ErrorMessage));
        }

        return CreatedAtAction(
            nameof(GetUsers),
            new { requestingUserId = request.AdminUserId },
            ApiResponse<UserResponse>.Ok(result.Value!, "User created successfully.")
        );
    }
}
