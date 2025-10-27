using Microsoft.AspNetCore.Mvc;
using GIDataBackend.Services;
using GIDataBackend.Models;
using GIDataBackend.Data;
using Microsoft.EntityFrameworkCore;

namespace GIDataBackend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class GroupsController : ControllerBase
    {
        private readonly IGroupService _groupService;
        private readonly ILogger<GroupsController> _logger;
        private readonly GIDataContext _context;

        public GroupsController(IGroupService groupService, ILogger<GroupsController> logger, GIDataContext context)
        {
            _groupService = groupService;
            _logger = logger;
            _context = context;
        }

        [HttpPost]
        public async Task<IActionResult> CreateGroup([FromBody] FilterGroup group)
        {
            var g = await _groupService.CreateGroupAsync(group);
            return CreatedAtAction(nameof(GetReportsForGroup), new { groupId = g.Id }, g);
        }

        // Criteria endpoints removed - dynamic criteria no longer supported

        [HttpPost("{groupId}/assign/{userId}")]
        public async Task<IActionResult> AssignUser(int groupId, string userId)
        {
            _logger.LogInformation("AssignUser: request to add user '{UserIdRaw}' to group {GroupId}", userId, groupId);
            // resolve userId which may be numeric or a username
            int resolvedId;
            if (!int.TryParse(userId, out resolvedId))
            {
                var u = await _context.Users.FirstOrDefaultAsync(x => x.Username == userId);
                if (u == null)
                {
                    _logger.LogWarning("AssignUser: could not resolve username '{UserIdRaw}'", userId);
                    return NotFound(new { message = "User not found" });
                }
                resolvedId = u.Id;
            }

            _logger.LogInformation("AssignUser: resolved user '{UserIdRaw}' to numeric id {ResolvedId}", userId, resolvedId);
            var ug = await _groupService.AssignUserToGroupAsync(resolvedId, groupId);
            _logger.LogInformation("AssignUser: assignment complete, UserGroupId={UserGroupId}", ug?.Id);
            return Ok(ug);
        }

        [HttpDelete("{groupId}/assign/{userId}")]
        public async Task<IActionResult> RemoveUser(int groupId, string userId)
        {
            _logger.LogInformation("RemoveUser: request to remove user '{UserIdRaw}' from group {GroupId}", userId, groupId);
            int resolvedId;
            if (!int.TryParse(userId, out resolvedId))
            {
                var u = await _context.Users.FirstOrDefaultAsync(x => x.Username == userId);
                if (u == null)
                {
                    _logger.LogWarning("RemoveUser: could not resolve username '{UserIdRaw}'", userId);
                    return NotFound(new { message = "User not found" });
                }
                resolvedId = u.Id;
            }

            var removed = await _groupService.RemoveUserFromGroupAsync(resolvedId, groupId);
            if (!removed) return NotFound(new { message = "User not assigned to group" });
            return Ok(new { success = true });
        }

    [HttpPost("{groupId}/reports")]
        public async Task<IActionResult> GetReportsForGroup(int groupId)
        {
            var reports = await _groupService.GetReportsForGroupAsync(groupId);
            return Ok(reports);
        }

    // Use an explicit 'list' route to separate listing from creation POSTs
    [HttpPost("list")]
        public async Task<IActionResult> GetAllGroups()
        {
            var groups = await _groupService.GetAllGroupsAsync();
            return Ok(groups);
        }

    [HttpPost("{groupId}")]
        public async Task<IActionResult> GetGroup(int groupId)
        {
            var group = await _groupService.GetGroupByIdAsync(groupId);
            if (group == null) return NotFound();
            return Ok(group);
        }

    [HttpPost("user/{userId}/reports")]
        public async Task<IActionResult> GetReportsForUser(int userId)
        {
            var reports = await _groupService.GetReportsForUserAsync(userId);
            return Ok(reports);
        }
    }
}
