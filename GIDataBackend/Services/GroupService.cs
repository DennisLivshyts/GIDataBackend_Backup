using GIDataBackend.Data;
using GIDataBackend.Models;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;

namespace GIDataBackend.Services
{
    public class GroupService : IGroupService
    {
        private readonly GIDataContext _context;
        private readonly ILogger<GroupService> _logger;

        public GroupService(GIDataContext context, ILogger<GroupService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<FilterGroup> CreateGroupAsync(FilterGroup group)
        {
            _context.FilterGroups.Add(group);
            await _context.SaveChangesAsync();
            return group;
        }

        // Criteria table removed; dynamic criteria creation is disabled.

        public async Task<UserGroup> AssignUserToGroupAsync(int userId, int groupId)
        {
            // Prevent duplicate assignment to same group
            var existing = await _context.UserGroups.FirstOrDefaultAsync(x => x.UserId == userId && x.FilterGroupId == groupId);
            if (existing != null)
            {
                _logger.LogInformation("AssignUserToGroupAsync: existing mapping found UserId={UserId} GroupId={GroupId} UserGroupId={UserGroupId}", userId, groupId, existing.Id);
                return existing;
            }

            // Enforce single-group-per-user: remove other mappings for this user
            var otherMappings = await _context.UserGroups.Where(x => x.UserId == userId && x.FilterGroupId != groupId).ToListAsync();
            if (otherMappings.Any())
            {
                _logger.LogInformation("AssignUserToGroupAsync: removing {Count} other group mappings for UserId={UserId}", otherMappings.Count, userId);
                _context.UserGroups.RemoveRange(otherMappings);
            }

            var ug = new UserGroup { UserId = userId, FilterGroupId = groupId };
            try
            {
                _logger.LogInformation("AssignUserToGroupAsync: adding UserId={UserId} to GroupId={GroupId}", userId, groupId);
                _context.UserGroups.Add(ug);
                await _context.SaveChangesAsync();
                _logger.LogInformation("AssignUserToGroupAsync: saved UserGroup Id={UserGroupId}", ug.Id);
                return ug;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "AssignUserToGroupAsync: failed to assign UserId={UserId} to GroupId={GroupId}", userId, groupId);
                throw;
            }
        }

        public async Task<bool> RemoveUserFromGroupAsync(int userId, int groupId)
        {
            var mapping = await _context.UserGroups.FirstOrDefaultAsync(x => x.UserId == userId && x.FilterGroupId == groupId);
            if (mapping == null) return false;
            _context.UserGroups.Remove(mapping);
            await _context.SaveChangesAsync();
            _logger.LogInformation("RemoveUserFromGroupAsync: removed mapping Id={UserGroupId} UserId={UserId} GroupId={GroupId}", mapping.Id, userId, groupId);
            return true;
        }

        public async Task<IEnumerable<GIDataReport>> GetReportsForGroupAsync(int groupId)
        {
            // Determine which physical table to use based on group name.
            var group = await _context.FilterGroups.FindAsync(groupId);
            if (group == null) return Enumerable.Empty<GIDataReport>();

            var tableName = ResolveTableForGroup(group);
            // Query the appropriate DbSet and map to GIDataReport
            List<GIDataReport> results = new List<GIDataReport>();
            if (tableName == "tbl_GIData_Report_Pedi")
            {
                var rows = await _context.GIDataReportsPedi.AsNoTracking().ToListAsync();
                results.AddRange(rows.Select(r => new GIDataReport
                {
                    ProcedureID = r.ProcedureID,
                    LastName = r.LastName,
                    FirstName = r.FirstName,
                    MRN = r.MRN,
                    DOB = r.DOB,
                    ExamDate = r.ExamDate,
                    ProcedureType = r.ProcedureType,
                    Attending = r.Attending,
                    ImageDirectory = r.ImageDirectory,
                    ImageCount = r.ImageCount,
                    VideoDirectory = r.VideoDirectory,
                    VideoCount = r.VideoCount,
                    Facility = r.Facility,
                    ImageFound = r.ImageFound,
                    VideoFound = r.VideoFound,
                    PDFFound = r.PDFFound,
                    InfoFileFound = r.InfoFileFound,
                    PDFDirectory = r.PDFDirectory,
                    PDFFileName = r.PDFFileName
                }));
            }
            else if (tableName == "tbl_GIData_Report_NonPedi")
            {
                var rows = await _context.GIDataReportsNonPedi.AsNoTracking().ToListAsync();
                results.AddRange(rows.Select(r => new GIDataReport
                {
                    ProcedureID = r.ProcedureID,
                    LastName = r.LastName,
                    FirstName = r.FirstName,
                    MRN = r.MRN,
                    DOB = r.DOB,
                    ExamDate = r.ExamDate,
                    ProcedureType = r.ProcedureType,
                    Attending = r.Attending,
                    ImageDirectory = r.ImageDirectory,
                    ImageCount = r.ImageCount,
                    VideoDirectory = r.VideoDirectory,
                    VideoCount = r.VideoCount,
                    Facility = r.Facility,
                    ImageFound = r.ImageFound,
                    VideoFound = r.VideoFound,
                    PDFFound = r.PDFFound,
                    InfoFileFound = r.InfoFileFound,
                    PDFDirectory = r.PDFDirectory,
                    PDFFileName = r.PDFFileName
                }));
            }
            else
            {
                var rows = await _context.GIDataReportsAll.AsNoTracking().ToListAsync();
                results.AddRange(rows.Select(r => new GIDataReport
                {
                    ProcedureID = r.ProcedureID,
                    LastName = r.LastName,
                    FirstName = r.FirstName,
                    MRN = r.MRN,
                    DOB = r.DOB,
                    ExamDate = r.ExamDate,
                    ProcedureType = r.ProcedureType,
                    Attending = r.Attending,
                    ImageDirectory = r.ImageDirectory,
                    ImageCount = r.ImageCount,
                    VideoDirectory = r.VideoDirectory,
                    VideoCount = r.VideoCount,
                    Facility = r.Facility,
                    ImageFound = r.ImageFound,
                    VideoFound = r.VideoFound,
                    PDFFound = r.PDFFound,
                    InfoFileFound = r.InfoFileFound,
                    PDFDirectory = r.PDFDirectory,
                    PDFFileName = r.PDFFileName
                }));
            }

            return results;
        }

        public async Task<IEnumerable<GIDataReport>> GetReportsForUserAsync(int userId)
        {
            var userGroupRecords = await _context.UserGroups.Where(ug => ug.UserId == userId).ToListAsync();
            _logger.LogInformation("GetReportsForUserAsync: user {UserId} has {Count} UserGroup mappings", userId, userGroupRecords.Count);
            if (userGroupRecords.Any())
            {
                foreach (var ugr in userGroupRecords)
                {
                    try
                    {
                        var fg = await _context.FilterGroups.FindAsync(ugr.FilterGroupId);
                        _logger.LogInformation("GetReportsForUserAsync: mapping Id={UserGroupId} FilterGroupId={FilterGroupId} => FilterGroupName='{FilterGroupName}' GroupType={GroupType}", ugr.Id, ugr.FilterGroupId, fg?.Name, fg?.GroupType);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "GetReportsForUserAsync: failed to lookup FilterGroup {FilterGroupId}", ugr.FilterGroupId);
                    }
                }
            }
            if (userGroupRecords == null || userGroupRecords.Count == 0)
            {
                // No group -> show the All table
                var rows = await _context.GIDataReports.FromSqlRaw("SELECT * FROM tbl_GIData_Report_All").ToListAsync();
                return rows;
            }

            // Determine highest-priority table among assigned groups. Priority: Pedi -> NonPedi -> All
            string? chosenTable = null;
            foreach (var ug in userGroupRecords)
            {
                var g = await _context.FilterGroups.FindAsync(ug.FilterGroupId);
                if (g == null) continue;
                var t = ResolveTableForGroup(g);
                if (t == "tbl_GIData_Report_Pedi") { chosenTable = t; break; }
                if (t == "tbl_GIData_Report_NonPedi") chosenTable ??= t;
                chosenTable ??= "tbl_GIData_Report_All";
            }

            chosenTable ??= "tbl_GIData_Report_All";
            _logger.LogInformation("GetReportsForUserAsync: resolved user {UserId} -> table {Table}", userId, chosenTable);
            // Query appropriate DbSet and map
            if (chosenTable == "tbl_GIData_Report_Pedi")
            {
                var rows = await _context.GIDataReportsPedi.AsNoTracking().ToListAsync();
                return rows.Select(r => new GIDataReport
                {
                    ProcedureID = r.ProcedureID,
                    LastName = r.LastName,
                    FirstName = r.FirstName,
                    MRN = r.MRN,
                    DOB = r.DOB,
                    ExamDate = r.ExamDate,
                    ProcedureType = r.ProcedureType,
                    Attending = r.Attending,
                    ImageDirectory = r.ImageDirectory,
                    ImageCount = r.ImageCount,
                    VideoDirectory = r.VideoDirectory,
                    VideoCount = r.VideoCount,
                    Facility = r.Facility,
                    ImageFound = r.ImageFound,
                    VideoFound = r.VideoFound,
                    PDFFound = r.PDFFound,
                    InfoFileFound = r.InfoFileFound,
                    PDFDirectory = r.PDFDirectory,
                    PDFFileName = r.PDFFileName
                }).ToList();
            }

            if (chosenTable == "tbl_GIData_Report_NonPedi")
            {
                var rows = await _context.GIDataReportsNonPedi.AsNoTracking().ToListAsync();
                return rows.Select(r => new GIDataReport
                {
                    ProcedureID = r.ProcedureID,
                    LastName = r.LastName,
                    FirstName = r.FirstName,
                    MRN = r.MRN,
                    DOB = r.DOB,
                    ExamDate = r.ExamDate,
                    ProcedureType = r.ProcedureType,
                    Attending = r.Attending,
                    ImageDirectory = r.ImageDirectory,
                    ImageCount = r.ImageCount,
                    VideoDirectory = r.VideoDirectory,
                    VideoCount = r.VideoCount,
                    Facility = r.Facility,
                    ImageFound = r.ImageFound,
                    VideoFound = r.VideoFound,
                    PDFFound = r.PDFFound,
                    InfoFileFound = r.InfoFileFound,
                    PDFDirectory = r.PDFDirectory,
                    PDFFileName = r.PDFFileName
                }).ToList();
            }

            var rowsAll = await _context.GIDataReportsAll.AsNoTracking().ToListAsync();
            return rowsAll.Select(r => new GIDataReport
            {
                ProcedureID = r.ProcedureID,
                LastName = r.LastName,
                FirstName = r.FirstName,
                MRN = r.MRN,
                DOB = r.DOB,
                ExamDate = r.ExamDate,
                ProcedureType = r.ProcedureType,
                Attending = r.Attending,
                ImageDirectory = r.ImageDirectory,
                ImageCount = r.ImageCount,
                VideoDirectory = r.VideoDirectory,
                VideoCount = r.VideoCount,
                Facility = r.Facility,
                ImageFound = r.ImageFound,
                VideoFound = r.VideoFound,
                PDFFound = r.PDFFound,
                InfoFileFound = r.InfoFileFound,
                PDFDirectory = r.PDFDirectory,
                PDFFileName = r.PDFFileName
            }).ToList();
        }

        private string ResolveTableForGroup(FilterGroup group)
        {
            if (group == null) return "tbl_GIData_Report_All";
            // Prefer explicit GroupType when set
            switch (group.GroupType)
            {
                case GroupType.Pedi:
                    return "tbl_GIData_Report_Pedi";
                case GroupType.NonPedi:
                    return "tbl_GIData_Report_NonPedi";
                case GroupType.All:
                default:
                    // fall through to name-based fallback
                    break;
            }

            var name = (group.Name ?? string.Empty).ToLowerInvariant();
            if (name.Contains("pedi") || name.Contains("pediatric") || name.Contains("pulmonary")) return "tbl_GIData_Report_Pedi";
            if (name.Contains("gi") || name.Contains("gastro") || name.Contains("nonpedi")) return "tbl_GIData_Report_NonPedi";
            return "tbl_GIData_Report_All";
        }

        public async Task<IEnumerable<FilterGroup>> GetAllGroupsAsync()
        {
            return await _context.FilterGroups
                .Include(g => g.UserGroups)
                .ToListAsync();
        }

        public async Task<string> ResolveTableForUserAsync(int userId)
        {
            var userGroupRecords = await _context.UserGroups.Where(ug => ug.UserId == userId).ToListAsync();
            if (userGroupRecords == null || userGroupRecords.Count == 0)
            {
                return "tbl_GIData_Report_All";
            }

            string? chosenTable = null;
            foreach (var ug in userGroupRecords)
            {
                var g = await _context.FilterGroups.FindAsync(ug.FilterGroupId);
                if (g == null) continue;
                var t = ResolveTableForGroup(g);
                if (t == "tbl_GIData_Report_Pedi") { chosenTable = t; break; }
                if (t == "tbl_GIData_Report_NonPedi") chosenTable ??= t;
                chosenTable ??= "tbl_GIData_Report_All";
            }

            return chosenTable ?? "tbl_GIData_Report_All";
        }

        public async Task<FilterGroup?> GetGroupByIdAsync(int groupId)
        {
            return await _context.FilterGroups
                .Include(g => g.UserGroups)
                .FirstOrDefaultAsync(g => g.Id == groupId);
        }

        // Dynamic criteria evaluation removed along with table; static group tables are used instead
    }
}
