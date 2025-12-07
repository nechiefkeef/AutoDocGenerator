using AutoDocGenerator.Data;
using AutoDocGenerator.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GitLabApiClient;
using Octokit;
using System.Diagnostics;

namespace AutoDocGenerator.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;
        public HomeController(ApplicationDbContext context) { _context = context; }

        public async Task<IActionResult> Index()
        {
            try
            {
                var accessToken = await HttpContext.GetTokenAsync("access_token");
                if (string.IsNullOrEmpty(accessToken)) return new ChallengeResult();

                var authResult = await HttpContext.AuthenticateAsync();
                var loginProvider = authResult.Properties.Items[".AuthScheme"];

                var unifiedRepos = new List<UnifiedRepository>();

                if (loginProvider == "GitHub")
                {
                    var github = new GitHubClient(new ProductHeaderValue("AutoDocGenerator"));
                    github.Credentials = new Credentials(accessToken);
                    var repos = await github.Repository.GetAllForCurrent();
                    unifiedRepos = repos.Select(r => new UnifiedRepository
                    {
                        FullName = r.FullName,
                        Name = r.Name,
                        Owner = r.Owner.Login,
                        Provider = "GitHub"
                    }).ToList();
                }
                else if (loginProvider == "GitLab")
                {
                    var gitlab = new GitLabClient("https://gitlab.com", accessToken);
                    var projects = await gitlab.Projects.GetAsync(options =>
                    {
                        options.Owned = true; 
                    });

                    unifiedRepos = projects.Select(p => new UnifiedRepository
                    {
                        FullName = p.PathWithNamespace,
                        Name = p.Name,
                        Owner = p.Namespace.FullPath,
                        Provider = "GitLab"
                    }).ToList();
                }
                var urlList = await _context.Repositories.Select(r => r.Url).ToListAsync();
                var analyzedRepoUrls = urlList.ToHashSet();
                ViewBag.AnalyzedRepoUrls = analyzedRepoUrls;

                return View(unifiedRepos);
            }
            catch (Exception ex)
            {
                ViewBag.ErrorMessage = ex.ToString();
                return View("Error", new ErrorViewModel { RequestId = System.Diagnostics.Activity.Current?.Id ?? HttpContext.TraceIdentifier });
            }
        }
        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = System.Diagnostics.Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}