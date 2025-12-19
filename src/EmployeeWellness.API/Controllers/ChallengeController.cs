using EmployeeWellness.Application.Commands.AddUserWithChallenge;
using EmployeeWellness.Application.Commands.CreateChallengeWithAccess;
using EmployeeWellness.Application.Commands.SubmitProgress;
using EmployeeWellness.Application.Queries.GetActiveChallenges;
using EmployeeWellness.Application.Queries.GetLeaderboard;
using EmployeeWellness.Domain.DTOs.Common;
using EmployeeWellness.Domain.DTOs.Requests;
using EmployeeWellness.Domain.DTOs.Responses;
using EmployeeWellness.Infrastructure.Persistence.Repositories.Interfaces;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeWellness.API.Controllers;

[ApiController]
[Route("api/challenges")]
[Produces("application/json")]
public class ChallengeController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly IUserRepository _userRepository;
    private readonly ILogger<ChallengeController> _logger;

    public ChallengeController(
        IMediator mediator,
        IUserRepository userRepository,
        ILogger<ChallengeController> logger)
    {
        _mediator = mediator;
        _userRepository = userRepository;
        _logger = logger;
    }

    /// <summary>
    /// Creates a new wellness challenge.
    /// Access: Admin only
    /// </summary>
    /// <param name="request">Challenge details with requesting user ID</param>
    /// <returns>The created challenge</returns>
    /// <response code="201">Challenge created successfully</response>
    /// <response code="400">Invalid request data</response>
    /// <response code="403">Access denied - Admin role required</response>
    /// <response code="404">User not found</response>
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<ChallengeResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CreateChallenge([FromBody] CreateChallengeRequest request)
    {
        // Check user access
        var user = await _userRepository.GetWithRolesAsync(request.RequestingUserId);
        if (user == null)
        {
            return NotFound(ApiResponse<object>.Fail($"User with ID '{request.RequestingUserId}' not found."));
        }

        if (!user.IsAdmin())
        {
            _logger.LogWarning("User {UserId} denied access to CreateChallenge - Admin role required", request.RequestingUserId);
            return StatusCode(StatusCodes.Status403Forbidden,
                ApiResponse<object>.Fail("Access denied. Only Admin users can create challenges."));
        }

        _logger.LogInformation("Admin {UserId} creating challenge: {ChallengeName}", request.RequestingUserId, request.Name);

        var command = new CreateChallengeWithAccessCommand(
            request.RequestingUserId,
            request.Name,
            request.Goal,
            request.StartDate,
            request.EndDate
        );

        var result = await _mediator.Send(command);

        if (result.IsFailure)
        {
            return BadRequest(ApiResponse<object>.Fail(result.ErrorMessage));
        }

        return CreatedAtAction(
            nameof(GetTop10Leaderboard),
            new { challengeId = result.Value!.Id, userId = request.RequestingUserId },
            ApiResponse<ChallengeResponse>.Ok(result.Value!, "Challenge created successfully.")
        );
    }

    /// <summary>
    /// Enrolls a user in a challenge.
    /// Access: Admin only
    /// </summary>
    /// <param name="request">Admin User ID, Target User ID and Challenge ID</param>
    /// <returns>The enrolled user details</returns>
    /// <response code="201">User enrolled successfully</response>
    /// <response code="400">Invalid request or user already enrolled</response>
    /// <response code="403">Access denied - Admin role required</response>
    /// <response code="404">User or Challenge not found</response>
    [HttpPost("enroll")]
    [ProducesResponseType(typeof(ApiResponse<UserResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> EnrollUserToChallenge([FromBody] EnrollUserRequest request)
    {
        // Check admin access
        var adminUser = await _userRepository.GetWithRolesAsync(request.AdminUserId);
        if (adminUser == null)
        {
            return NotFound(ApiResponse<object>.Fail($"Admin user with ID '{request.AdminUserId}' not found."));
        }

        if (!adminUser.IsAdmin())
        {
            _logger.LogWarning("User {UserId} denied access to EnrollUserToChallenge - Admin role required", request.AdminUserId);
            return StatusCode(StatusCodes.Status403Forbidden,
                ApiResponse<object>.Fail("Access denied. Only Admin users can enroll users to challenges."));
        }

        _logger.LogInformation("Admin {AdminId} enrolling user {UserId} to challenge {ChallengeId}",
            request.AdminUserId, request.UserId, request.ChallengeId);

        var command = new AddUserWithChallengeCommand(request.UserId, request.ChallengeId);
        var result = await _mediator.Send(command);

        if (result.IsFailure)
        {
            return BadRequest(ApiResponse<object>.Fail(result.ErrorMessage));
        }

        return CreatedAtAction(
            nameof(GetTop10Leaderboard),
            new { challengeId = request.ChallengeId, userId = request.AdminUserId },
            ApiResponse<UserResponse>.Ok(result.Value!, "User enrolled in challenge successfully.")
        );
    }

    /// <summary>
    /// Gets the top 10 leaderboard for a specific challenge.
    /// Access: Admin and User
    /// </summary>
    /// <param name="challengeId">The challenge ID</param>
    /// <param name="userId">The requesting user ID</param>
    /// <returns>Top 10 participants in the challenge</returns>
    /// <response code="200">Leaderboard retrieved successfully</response>
    /// <response code="403">Access denied - User not found or inactive</response>
    /// <response code="404">Challenge not found</response>
    [HttpGet("{challengeId:guid}/leaderboard")]
    [ProducesResponseType(typeof(ApiResponse<LeaderboardResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetTop10Leaderboard(
        [FromRoute] Guid challengeId,
        [FromQuery] Guid userId)
    {
        // Check user exists
        var user = await _userRepository.GetWithRolesAsync(userId);
        if (user == null)
        {
            return NotFound(ApiResponse<object>.Fail($"User with ID '{userId}' not found."));
        }

        if (!user.IsActive)
        {
            return StatusCode(StatusCodes.Status403Forbidden,
                ApiResponse<object>.Fail("Access denied. User account is inactive."));
        }

        // Both Admin and User can access leaderboard
        var roleName = user.IsAdmin() ? "Admin" : "User";
        _logger.LogInformation("{Role} {UserId} retrieving leaderboard for challenge {ChallengeId}",
            roleName, userId, challengeId);

        var query = new GetLeaderboardQuery(challengeId, 10);
        var result = await _mediator.Send(query);

        if (result.IsFailure)
        {
            return NotFound(ApiResponse<object>.Fail(result.ErrorMessage));
        }

        return Ok(ApiResponse<LeaderboardResponse>.Ok(result.Value!, "Top 10 leaderboard retrieved successfully."));
    }

	/// <summary>
	/// Gets active challenges for a user.
	/// Access: Admin and User (user can only see their own challenges)
	/// </summary>
	/// <param name="userId">The user ID to get challenges for</param>
	/// <param name="requestingUserId">The requesting user ID</param>
	/// <returns>List of active challenges</returns>
	/// <response code="200">Active challenges retrieved successfully</response>
	/// <response code="403">Access denied</response>
	/// <response code="404">User not found</response>
	[HttpGet("{userId:guid}/active-challenges")]
	[ProducesResponseType(typeof(ApiResponse<List<ActiveChallengeDto>>), StatusCodes.Status200OK)]
	[ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
	[ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
	public async Task<IActionResult> GetActiveChallenges(
		[FromRoute] Guid userId,
		[FromQuery] Guid requestingUserId)
	{
		// Check requesting user exists
		var requestingUser = await _userRepository.GetWithRolesAsync(requestingUserId);
		if (requestingUser == null)
		{
			return NotFound(ApiResponse<object>.Fail($"Requesting user with ID '{requestingUserId}' not found."));
		}

		// User can only see their own challenges, Admin can see anyone's
		if (!requestingUser.IsAdmin() && requestingUserId != userId)
		{
			_logger.LogWarning("User {RequestingUserId} denied access to view challenges of user {UserId}",
				requestingUserId, userId);
			return StatusCode(StatusCodes.Status403Forbidden,
				ApiResponse<object>.Fail("Access denied. You can only view your own active challenges."));
		}

		var roleName = requestingUser.IsAdmin() ? "Admin" : "User";
		_logger.LogInformation("{Role} {RequestingUserId} retrieving active challenges for user {UserId}",
			roleName, requestingUserId, userId);

		var query = new GetActiveChallengesQuery(userId);
		var result = await _mediator.Send(query);

		if (result.IsFailure)
		{
			return BadRequest(ApiResponse<object>.Fail(result.ErrorMessage));
		}

		return Ok(ApiResponse<List<ActiveChallengeDto>>.Ok(result.Value!, "Active challenges retrieved successfully."));
	}

	/// <summary>
	/// Submits progress for a challenge.
	/// Access: User only (can only submit their own progress)
	/// </summary>
	/// <param name="challengeId">The challenge ID</param>
	/// <param name="request">Progress details</param>
	/// <returns>Progress submission confirmation</returns>
	/// <response code="202">Progress submitted successfully</response>
	/// <response code="400">Invalid request data</response>
	/// <response code="403">Access denied</response>
	/// <response code="404">Challenge or user not found</response>
	[HttpPost("{challengeId:guid}/progress")]
	[ProducesResponseType(typeof(ApiResponse<ProgressResponse>), StatusCodes.Status202Accepted)]
	[ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
	[ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
	[ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
	public async Task<IActionResult> SubmitProgress(
		[FromRoute] Guid challengeId,
		[FromBody] SubmitProgressRequest request)
	{
		// Check user exists
		var user = await _userRepository.GetWithRolesAsync(request.UserId);
		if (user == null)
		{
			return NotFound(ApiResponse<object>.Fail($"User with ID '{request.UserId}' not found."));
		}

		if (!user.IsActive)
		{
			return StatusCode(StatusCodes.Status403Forbidden,
				ApiResponse<object>.Fail("Access denied. User account is inactive."));
		}

		_logger.LogInformation("User {UserId} submitting progress for challenge {ChallengeId}",
			request.UserId, challengeId);

		var command = new SubmitProgressCommand(
			challengeId,
			request.UserId,
			request.Value,
			request.Timestamp
		);

		var result = await _mediator.Send(command);

		if (result.IsFailure)
		{
			return BadRequest(ApiResponse<object>.Fail(result.ErrorMessage));
		}

		return AcceptedAtAction(
			nameof(GetActiveChallenges),
			new { userId = request.UserId, requestingUserId = request.UserId },
			ApiResponse<ProgressResponse>.Ok(result.Value!, "Progress submitted successfully.")
		);
	}
}
