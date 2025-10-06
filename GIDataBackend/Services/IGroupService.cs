using GIDataBackend.Models;
namespace GIDataBackend.Services
{
    public interface IGroupService
    {
    Task<FilterGroup> CreateGroupAsync(FilterGroup group);
    Task<UserGroup> AssignUserToGroupAsync(int userId, int groupId);
        Task<bool> RemoveUserFromGroupAsync(int userId, int groupId);
        Task<IEnumerable<GIDataReport>> GetReportsForGroupAsync(int groupId);
        Task<IEnumerable<GIDataReport>> GetReportsForUserAsync(int userId);
    Task<string> ResolveTableForUserAsync(int userId);
        Task<IEnumerable<FilterGroup>> GetAllGroupsAsync();
        Task<FilterGroup?> GetGroupByIdAsync(int groupId);
    }
}
