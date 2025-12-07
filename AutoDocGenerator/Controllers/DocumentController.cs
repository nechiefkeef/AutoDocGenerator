using AutoDocGenerator.Data;
using AutoDocGenerator.Data.Entities;
using AutoDocGenerator.Models;
using AutoDocGenerator.Services;
using LibGit2Sharp;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace AutoDocGenerator.Controllers
{
    [Authorize]
    public class DocumentController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly RoslynAnalysisService _analysisService;
        private readonly MermaidGeneratorService _mermaidGeneratorService;

        public DocumentController(ApplicationDbContext context, RoslynAnalysisService analysisService, MermaidGeneratorService mermaidGeneratorService)
        {
            _context = context;
            _analysisService = analysisService;
            _mermaidGeneratorService = mermaidGeneratorService;
        }

        [HttpGet]
        public async Task<IActionResult> Analyze(string owner, string repoName, string provider)
        {
            var tempPath = Path.Combine(Path.GetTempPath(), "AutoDocRepos", Guid.NewGuid().ToString());
            try
            {
                var accessToken = await HttpContext.GetTokenAsync("access_token");
                if (string.IsNullOrEmpty(accessToken)) return new ChallengeResult(provider);

                
                string cloneUrl;
                string repoUrl;

                if (provider == "GitHub")
                {
                    cloneUrl = $"https://{accessToken}@github.com/{owner}/{repoName}.git";
                    repoUrl = $"https://github.com/{owner}/{repoName}";
                }
                else if (provider == "GitLab")
                {
                   
                    cloneUrl = $"https://oauth2:{accessToken}@gitlab.com/{owner}/{repoName}.git";
                    repoUrl = $"https://gitlab.com/{owner}/{repoName}";
                }
                else
                {
                    throw new NotSupportedException("Выбранный провайдер не поддерживается.");
                }
                

                Directory.CreateDirectory(tempPath);
                Debug.WriteLine($"Клонирование из {cloneUrl} в {tempPath}");
                Repository.Clone(cloneUrl, tempPath);

                var projectFile = Directory.GetFiles(tempPath, "*.csproj", SearchOption.AllDirectories).FirstOrDefault();
                if (projectFile == null) throw new FileNotFoundException("С# проект (*.csproj) не найден.");

                var processInfo = new ProcessStartInfo
                {
                    FileName = "dotnet",
                    Arguments = $"restore \"{projectFile}\"",
                    RedirectStandardOutput = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                using (var process = Process.Start(processInfo))
                {
                    await process.WaitForExitAsync();
                    if (process.ExitCode != 0)
                    {
                        Debug.WriteLine($"Ошибка восстановления пакетов: {await process.StandardOutput.ReadToEndAsync()}");
                    }
                }

                var repositoryEntity = await _context.Repositories.FirstOrDefaultAsync(r => r.Url == repoUrl)
                                     ?? new AnalyzedRepository { Name = repoName, Owner = owner, Url = repoUrl };

                var analysisResult = await _analysisService.AnalyzeProjectAsync(projectFile);

                var snapshot = new DocumentationSnapshot
                {
                    AnalysisDate = DateTime.UtcNow,
                    AnalyzedRepository = repositoryEntity
                };

                if (analysisResult.ErModels.Any())
                {
                    var mainErModel = analysisResult.ErModels.First();
                    snapshot.ErDiagram = _mermaidGeneratorService.GenerateErDiagram(mainErModel);
                }

                foreach (var classDoc in analysisResult.ClassDocumentations)
                {
                    var diagramText = _mermaidGeneratorService.GenerateClassDiagram(classDoc);
                    var classEntity = new ClassDocumentationEntity { Name = classDoc.Name, MermaidDiagram = diagramText };
                    foreach (var methodDoc in classDoc.Methods)
                    {
                        classEntity.Methods.Add(new MethodDocumentationEntity { Name = methodDoc.Name, Signature = methodDoc.Signature, Summary = methodDoc.Summary, Returns = methodDoc.Returns });
                    }
                    snapshot.Classes.Add(classEntity);
                }

                _context.Add(snapshot);
                await _context.SaveChangesAsync();

                return RedirectToAction("ViewSnapshot", new { id = snapshot.Id });
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"ПРОИЗОШЛА ОШИБКА В КОНТРОЛЛЕРЕ: {ex}");
                ViewBag.ErrorMessage = ex.ToString();
                return View("Error", new ErrorViewModel { RequestId = System.Diagnostics.Activity.Current?.Id ?? HttpContext.TraceIdentifier });
            }
            finally
            {
                if (Directory.Exists(tempPath))
                {
                    try { Directory.Delete(tempPath, true); } catch {  }
                }
            }
        }

        [HttpGet]
        public async Task<IActionResult> ViewSnapshot(int id)
        {
            var snapshot = await _context.Snapshots
                .Include(s => s.AnalyzedRepository)
                .Include(s => s.Classes)
                .ThenInclude(c => c.Methods)
                .FirstOrDefaultAsync(s => s.Id == id);
            if (snapshot == null) return NotFound();
            return View("AnalysisResult", snapshot);
        }

        [HttpGet]
        public async Task<IActionResult> HistoryByName(string owner, string repoName)
        {
         
            var repository = await _context.Repositories.FirstOrDefaultAsync(r => r.Owner == owner && r.Name == repoName);
            if (repository == null) return NotFound("История для данного репозитория не найдена.");

            var snapshots = await _context.Snapshots.Where(s => s.AnalyzedRepositoryId == repository.Id).OrderByDescending(s => s.AnalysisDate).ToListAsync();
            ViewBag.RepoName = repository.Name;
            return View("History", snapshots);
        }
    }
}