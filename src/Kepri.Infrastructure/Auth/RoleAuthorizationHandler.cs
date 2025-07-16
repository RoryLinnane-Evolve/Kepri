using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using System;
using System.Data;
using System.Security.Claims;
using System.Threading.Tasks;

public class RoleAuthorizationHandler : AuthorizationHandler<RoleRequirement>
{
    private readonly IDbConnection _dbConnection;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public RoleAuthorizationHandler(IDbConnection dbConnection, IHttpContextAccessor httpContextAccessor)
    {
        _dbConnection = dbConnection;
        _httpContextAccessor = httpContextAccessor;
    }

    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, RoleRequirement requirement)
    {
        if(_httpContextAccessor.HttpContext is null)
            context.Fail();

        var userId = _httpContextAccessor.HttpContext!.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (string.IsNullOrEmpty(userId) || !Guid.TryParse(userId, out var userGuid))
        {
            context.Fail();
            return;
        }

        const string query = @"
            SELECT COUNT(*) 
            FROM user_roles 
            WHERE user_id = @UserId AND role_id = @RoleId";

        var roleCount = await _dbConnection.QuerySingleAsync<int>(query, new { UserId = userGuid, RoleId = requirement.RoleId });

        if (roleCount > 0)
            context.Succeed(requirement);
        else
            context.Fail();
    }
}

public class RoleRequirement : IAuthorizationRequirement
{
    public int RoleId { get; }

    public RoleRequirement(int roleId)
    {
        RoleId = roleId;
    }
}