using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;
using ASP_GCH1108.Data;
using ASP_GCH1108.Models;
using Microsoft.AspNetCore.Authorization;

public class JobListsController : Controller
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly ApplicationDbContext _context;

    public JobListsController(UserManager<IdentityUser> userManager, ApplicationDbContext context)
    {
        _userManager = userManager;
        _context = context;
    }

    [Authorize(Roles = "Employer,Admin")]
    public async Task<IActionResult> Index(string searchString)
    {
        var jobLists = _context.JobList.AsQueryable();
        
        // If user is Employer, only show their jobs. Admin can see all jobs.
        if (User.IsInRole("Employer") && !User.IsInRole("Admin"))
        {
            string UserName = _userManager.GetUserName(User);
            jobLists = jobLists.Where(j => j.UserName.Equals(UserName));
        }
        
        if (!string.IsNullOrEmpty(searchString))
        {
            jobLists = jobLists.Where(j => 
                j.JobTitle.Contains(searchString) || 
                j.JobDescription.Contains(searchString) || 
                j.RequiredProfiles.Contains(searchString));
        }
        
        return View(await jobLists.ToListAsync());
    }

    [Authorize(Roles = "JobSeeker")]
    public async Task<IActionResult> AvailableJobs(string searchString)
    {
        var jobLists = _context.JobList.Where(j => j.status);
        
        if (!string.IsNullOrEmpty(searchString))
        {
            jobLists = jobLists.Where(j => 
                j.JobTitle.Contains(searchString) || 
                j.JobDescription.Contains(searchString) || 
                j.RequiredProfiles.Contains(searchString));
        }
        
        return View(await jobLists.ToListAsync());
    }

    [Authorize(Roles = "Employer,Admin")]
    public IActionResult Create()
    {
        return View();
    }

    [Authorize(Roles = "Employer,Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(JobList jobList)
    {
        if (ModelState.IsValid)
        {
            var userId = _userManager.GetUserId(User);
            var userName = _userManager.GetUserName(User);
            
            if (string.IsNullOrEmpty(userId))
            {
                ModelState.AddModelError("", "User ID is required.");
                return View(jobList);
            }
            
            // Verify user exists
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                ModelState.AddModelError("", "User not found.");
                return View(jobList);
            }
            
            jobList.UserId = userId;
            jobList.UserName = userName;
            // Admin can create jobs with approved status, Employer jobs need approval
            jobList.status = User.IsInRole("Admin");
            _context.Add(jobList);
            await _context.SaveChangesAsync();
            
            if (User.IsInRole("Employer") && !User.IsInRole("Admin"))
            {
                TempData["SuccessMessage"] = "Job created successfully! Your job is pending admin approval and will be visible to job seekers once approved.";
            }
            else
            {
                TempData["SuccessMessage"] = "Job created successfully!";
            }
            
            return RedirectToAction(nameof(Index));
        }
        return View(jobList);
    }

    [Authorize(Roles = "Employer,Admin")]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var jobList = await _context.JobList.FindAsync(id);
        if (jobList == null)
        {
            return NotFound();
        }
        
        // Employer can only edit their own jobs
        if (User.IsInRole("Employer") && !User.IsInRole("Admin"))
        {
            string UserName = _userManager.GetUserName(User);
            if (jobList.UserName != UserName)
            {
                return Forbid();
            }
        }
        
        return View(jobList);
    }

    [Authorize(Roles = "Employer,Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("JobId,JobTitle,JobDescription,RequiredProfiles,ApplicationDeadline,Category")] JobList jobList)
    {
        if (id != jobList.JobId)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            try
            {
                var existingJob = await _context.JobList.FindAsync(id);
                if (existingJob == null)
                {
                    return NotFound();
                }
                
                // Employer can only edit their own jobs
                if (User.IsInRole("Employer") && !User.IsInRole("Admin"))
                {
                    string UserName = _userManager.GetUserName(User);
                    if (existingJob.UserName != UserName)
                    {
                        return Forbid();
                    }
                }

                existingJob.JobTitle = jobList.JobTitle;
                existingJob.JobDescription = jobList.JobDescription;
                existingJob.RequiredProfiles = jobList.RequiredProfiles;
                existingJob.ApplicationDeadline = jobList.ApplicationDeadline;
                existingJob.Category = jobList.Category;

                _context.Update(existingJob);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!JobListExists(jobList.JobId))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }
            return RedirectToAction(nameof(Index));
        }
        return View(jobList);
    }

    [Authorize(Roles = "Employer,Admin")]
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var jobList = await _context.JobList
            .FirstOrDefaultAsync(m => m.JobId == id);
        if (jobList == null)
        {
            return NotFound();
        }
        
        // Employer can only view their own jobs
        if (User.IsInRole("Employer") && !User.IsInRole("Admin"))
        {
            string UserName = _userManager.GetUserName(User);
            if (jobList.UserName != UserName)
            {
                return Forbid();
            }
        }

        return View(jobList);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Employer,Admin")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var jobList = await _context.JobList.FindAsync(id);
        if (jobList == null)
        {
            return NotFound();
        }
        
        // Employer can only delete their own jobs
        if (User.IsInRole("Employer") && !User.IsInRole("Admin"))
        {
            string UserName = _userManager.GetUserName(User);
            if (jobList.UserName != UserName)
            {
                return Forbid();
            }
        }
        
        _context.JobList.Remove(jobList);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Allow(int id)
    {
        var jobList = await _context.JobList.FindAsync(id);
        if (jobList == null)
        {
            return NotFound();
        }

        jobList.status = true;
        _context.Update(jobList);
        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(AdminManager));
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DetailsAdmin(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var jobList = await _context.JobList
            .FirstOrDefaultAsync(m => m.JobId == id);
        if (jobList == null)
        {
            return NotFound();
        }

        return View(jobList);
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> AdminManager()
    {
        return View(await _context.JobList.Where(j => j.status == false).ToListAsync());
    }

    [HttpPost, ActionName("AdminDeleteConfirmed")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> AdminDeleteConfirmed(int id)
    {
        var jobList = await _context.JobList.FindAsync(id);
        _context.JobList.Remove(jobList);
        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(AdminManager));
    }

    private bool JobListExists(int id)
    {
        return _context.JobList.Any(e => e.JobId == id);
    }
}
