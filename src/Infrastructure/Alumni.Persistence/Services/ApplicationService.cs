using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Alumni.Application.DTOs.Applications;
using Alumni.Application.Interfaces;
using Alumni.Persistence.Data;
using Microsoft.EntityFrameworkCore;
using ApplicationEntity = Alumni.Domain.Entities.Application;

namespace Alumni.Persistence.Services
{
    public class ApplicationService : IApplicationService
    {
        private readonly AlumniDbContext _context;
        private readonly IEmailService? _emailService;

        public ApplicationService(AlumniDbContext context, IEmailService? emailService = null)
        {
            _context = context;
            _emailService = emailService;
        }

        public async Task<ApplyResult> ApplyAsync(int jobId, int userId)
        {
            var job = await _context.JobPosts
                .Include(j => j.PostedByUser)
                .FirstOrDefaultAsync(j => j.Id == jobId);
            if (job == null)
            {
                return new ApplyResult(ApplyResultStatus.JobNotFound, null, $"ID {jobId} olan iş ilanı bulunamadı.");
            }

            var applicant = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);
            if (applicant == null)
            {
                return new ApplyResult(ApplyResultStatus.UserNotFound, null, $"ID {userId} olan kullanıcı bulunamadı.");
            }

            var alreadyApplied = await _context.Applications.AnyAsync(a => a.UserId == userId && a.JobPostId == jobId);
            if (alreadyApplied)
            {
                return new ApplyResult(ApplyResultStatus.AlreadyApplied, null, "Bu kullanıcı bu ilana daha önce başvuru yapmış.");
            }

            var application = new ApplicationEntity
            {
                UserId = userId,
                JobPostId = jobId,
                Status = "Applied",
                CreatedAt = DateTime.UtcNow
            };

            await _context.Applications.AddAsync(application);
            await _context.SaveChangesAsync();

            // Dış Servis (Out Service): Adaya onay ve ilan sahibine bildirim e-postası (fail-safe)
            if (_emailService != null)
            {
                await _emailService.SendJobApplicationSubmittedEmailAsync(
                    applicant.Email,
                    $"{applicant.FirstName} {applicant.LastName}",
                    job.Title,
                    job.Company,
                    job.PostedByUser?.Email,
                    job.PostedByUser != null ? $"{job.PostedByUser.FirstName} {job.PostedByUser.LastName}" : null);
            }

            return new ApplyResult(ApplyResultStatus.Success, application, "Başvuru başarıyla oluşturuldu.");
        }

        public async Task<List<ApplicationEntity>> GetAllAsync()
        {
            return await _context.Applications
                .OrderByDescending(a => a.CreatedAt)
                .ToListAsync();
        }

        public async Task<ApplicationEntity?> GetByIdAsync(int id)
        {
            return await _context.Applications
                .FirstOrDefaultAsync(a => a.Id == id);
        }

        public async Task<List<ApplicantDto>> GetApplicantsByJobIdAsync(int jobId)
        {
            return await _context.Applications
                .Include(a => a.User)
                .Where(a => a.JobPostId == jobId)
                .OrderByDescending(a => a.CreatedAt)
                .Select(a => new ApplicantDto
                {
                    ApplicationId = a.Id,
                    UserId = a.UserId,
                    FirstName = a.User != null ? a.User.FirstName : string.Empty,
                    LastName = a.User != null ? a.User.LastName : string.Empty,
                    Email = a.User != null ? a.User.Email : string.Empty,
                    Status = a.Status,
                    AppliedAt = a.CreatedAt
                })
                .ToListAsync();
        }

        public async Task<List<UserApplicationDto>> GetApplicationsByUserIdAsync(int userId)
        {
            return await _context.Applications
                .Include(a => a.JobPost)
                .Where(a => a.UserId == userId)
                .OrderByDescending(a => a.CreatedAt)
                .Select(a => new UserApplicationDto
                {
                    ApplicationId = a.Id,
                    JobPostId = a.JobPostId,
                    JobTitle = a.JobPost != null ? a.JobPost.Title : string.Empty,
                    Company = a.JobPost != null ? a.JobPost.Company : string.Empty,
                    Status = a.Status,
                    AppliedAt = a.CreatedAt
                })
                .ToListAsync();
        }

        public async Task<bool> UpdateStatusAsync(int id, string newStatus)
        {
            var application = await _context.Applications
                .Include(a => a.User)
                .Include(a => a.JobPost)
                .FirstOrDefaultAsync(a => a.Id == id);
            if (application == null) return false;

            application.Status = newStatus;
            await _context.SaveChangesAsync();

            // Dış Servis (Out Service): Başvuru durumu güncellenen adaya bildirim e-postası (fail-safe)
            if (_emailService != null && application.User != null && application.JobPost != null)
            {
                await _emailService.SendApplicationStatusUpdatedEmailAsync(
                    application.User.Email,
                    $"{application.User.FirstName} {application.User.LastName}",
                    application.JobPost.Title,
                    application.JobPost.Company,
                    newStatus);
            }

            return true;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var application = await _context.Applications.FirstOrDefaultAsync(a => a.Id == id);
            if (application == null) return false;

            _context.Applications.Remove(application);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
