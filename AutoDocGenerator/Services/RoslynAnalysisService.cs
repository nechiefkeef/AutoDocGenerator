using AutoDocGenerator.Models.Analysis;
using AutoDocGenerator.Models.ER;
using Microsoft.Build.Locator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Host.Mef;
using Microsoft.CodeAnalysis.MSBuild;
using System.Diagnostics;
using System.Xml;

namespace AutoDocGenerator.Services
{
    public class RoslynAnalysisService
    {
        private static bool _isMSBuildRegistered = false;

        public async Task<ProjectAnalysisResult> AnalyzeProjectAsync(string projectPath)
        {
            Debug.WriteLine("--- НАЧАЛО АНАЛИЗА ПРОЕКТА ---");
            FindAndRegisterMSBuild();

            var host = MefHostServices.Create(MefHostServices.DefaultAssemblies);
            using var workspace = MSBuildWorkspace.Create(new Dictionary<string, string>
            {
                ["ResolveAssemblyReferences"] = "true"
            }, host);

            var project = await workspace.OpenProjectAsync(projectPath);
            var compilation = await project.GetCompilationAsync();
            if (compilation == null)
            {
                throw new Exception("Не удалось получить компиляцию для проекта.");
            }

            var projectResult = new ProjectAnalysisResult();

            Debug.WriteLine("--- ПОИСК DbContext ---");
            var dbContextSymbol = compilation.GetTypeByMetadataName("Microsoft.EntityFrameworkCore.DbContext");
            if (dbContextSymbol != null)
            {
                Debug.WriteLine("Символ DbContext успешно найден. Начинаем поиск наследников...");
                var dbContextClasses = new List<INamedTypeSymbol>();

                await foreach (var type in GetAllTypes(compilation.SourceModule.GlobalNamespace))
                {
                    if (type.DeclaredAccessibility == Accessibility.Public)
                    {
                        Debug.WriteLine($"Найден тип: {type.Name}, Базовый тип: {type.BaseType?.ToDisplayString() ?? "null"}");
                    }

                    if (type.BaseType?.ToDisplayString() == "Microsoft.EntityFrameworkCore.DbContext")
                    {
                        Debug.WriteLine($"!!! НАЙДЕН НАСЛЕДНИК DbContext: {type.Name} !!!");
                        dbContextClasses.Add(type);
                    }
                }

                if (!dbContextClasses.Any())
                {
                    Debug.WriteLine("Не найдено ни одного класса, наследующего DbContext.");
                }

                foreach (var dbContext in dbContextClasses)
                {
                    Debug.WriteLine($"Анализируем DbContext: {dbContext.Name}");
                    var erModel = AnalyzeDbContext(dbContext);
                    projectResult.ErModels.Add(erModel);
                }
            }
            else
            {
                Debug.WriteLine("Символ Microsoft.EntityFrameworkCore.DbContext не найден в компиляции.");
            }

            Debug.WriteLine("--- АНАЛИЗ ОБЫЧНЫХ КЛАССОВ ---");
            foreach (var syntaxTree in compilation.SyntaxTrees)
            {
                var semanticModel = compilation.GetSemanticModel(syntaxTree);
                var root = await syntaxTree.GetRootAsync();
                var classNodes = root.DescendantNodes().OfType<ClassDeclarationSyntax>();
                foreach (var classNode in classNodes)
                {
                    AnalyzeClass(classNode, semanticModel, projectResult.ClassDocumentations);
                }
            }

            Debug.WriteLine("--- АНАЛИЗ ПРОЕКТА ЗАВЕРШЕН ---");
            return projectResult;
        }

        private void AnalyzeClass(ClassDeclarationSyntax classNode, SemanticModel semanticModel, List<ClassDocumentation> results)
        {
            if (semanticModel.GetDeclaredSymbol(classNode) is not INamedTypeSymbol classSymbol || classSymbol.DeclaredAccessibility != Accessibility.Public) return;

            var classDoc = new ClassDocumentation { Name = classSymbol.Name };

            if (classSymbol.BaseType != null && classSymbol.BaseType.SpecialType != SpecialType.System_Object)
            {
                classDoc.BaseClassName = classSymbol.BaseType.Name;
            }

            var propertySymbols = classSymbol.GetMembers().OfType<IPropertySymbol>().Where(p => p.DeclaredAccessibility == Accessibility.Public && !p.IsImplicitlyDeclared);
            foreach (var prop in propertySymbols)
            {
                classDoc.Properties.Add($"+ {prop.Type.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)} {prop.Name}");
            }

            var methodSymbols = classSymbol.GetMembers().OfType<IMethodSymbol>().Where(m => m.MethodKind == MethodKind.Ordinary && m.DeclaredAccessibility == Accessibility.Public && !m.IsImplicitlyDeclared);
            foreach (var methodSymbol in methodSymbols)
            {
                var methodDoc = new MethodDocumentation { Name = methodSymbol.Name, Signature = methodSymbol.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat) };
                var xmlComments = methodSymbol.GetDocumentationCommentXml();
                if (!string.IsNullOrEmpty(xmlComments))
                {
                    try
                    {
                        var xmlDoc = new XmlDocument();
                        xmlDoc.LoadXml(xmlComments);
                        methodDoc.Summary = xmlDoc.SelectSingleNode("member/summary")?.InnerText.Trim();
                        methodDoc.Returns = xmlDoc.SelectSingleNode("member/returns")?.InnerText.Trim();
                    }
                    catch { }
                }
                if (string.IsNullOrWhiteSpace(methodDoc.Summary))
                {
                    methodDoc.Summary = GenerateSummaryFromSymbol(methodSymbol);
                }
                classDoc.Methods.Add(methodDoc);
            }

            if (classDoc.Methods.Any() || classDoc.Properties.Any())
            {
                results.Add(classDoc);
            }
        }

        private string GenerateSummaryFromSymbol(IMethodSymbol methodSymbol)
        {
            var summaryBuilder = new System.Text.StringBuilder();
            summaryBuilder.Append($"Метод `{methodSymbol.Name}`");
            if (methodSymbol.Parameters.Any())
            {
                var paramsDescription = string.Join(", ", methodSymbol.Parameters.Select(p => $"`{p.Name}` (тип `{p.Type.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)}`)"));
                summaryBuilder.Append($" принимает следующие параметры: {paramsDescription}");
            }
            else
            {
                summaryBuilder.Append(" не принимает параметров");
            }
            if (methodSymbol.IsAsync) summaryBuilder.Append(" и выполняется асинхронно");
            if (methodSymbol.ReturnsVoid)
            {
                summaryBuilder.Append(". Ничего не возвращает (void).");
            }
            else
            {
                summaryBuilder.Append($". Возвращает значение типа `{methodSymbol.ReturnType.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)}`.");
            }
            return summaryBuilder.ToString();
        }

        private ErModel AnalyzeDbContext(INamedTypeSymbol dbContextSymbol)
        {
            var erModel = new ErModel { ContextName = dbContextSymbol.Name };

            var dbSetProperties = dbContextSymbol.GetMembers().OfType<IPropertySymbol>().Where(p => p.Type is INamedTypeSymbol typeSymbol && typeSymbol.Name == "DbSet" && typeSymbol.ContainingNamespace.ToDisplayString() == "Microsoft.EntityFrameworkCore");
            foreach (var dbSet in dbSetProperties)
            {
                if ((dbSet.Type as INamedTypeSymbol)?.TypeArguments.FirstOrDefault() is INamedTypeSymbol entitySymbol)
                {
                    var entity = new ErEntity { Name = entitySymbol.Name };
                    erModel.Entities.Add(entity);
                    erModel.SymbolToEntityMap[entitySymbol] = entity;
                }
            }

            foreach (var entitySymbol in erModel.SymbolToEntityMap.Keys.Cast<INamedTypeSymbol>())
            {
                var sourceEntity = erModel.SymbolToEntityMap[entitySymbol];
                foreach (var member in entitySymbol.GetMembers())
                {
                    if (member is not IPropertySymbol property) continue;

                    if (property.Type is INamedTypeSymbol collectionType && (collectionType.Name == "ICollection" || collectionType.Name == "List") && collectionType.TypeArguments.Length > 0 && collectionType.TypeArguments.First() is INamedTypeSymbol targetTypeMany && erModel.SymbolToEntityMap.ContainsKey(targetTypeMany))
                    {
                        sourceEntity.Relationships.Add(new ErRelationship { TargetEntityName = targetTypeMany.Name, Type = "one-to-many" });
                    }
                    else if (property.Type is INamedTypeSymbol targetTypeOne && erModel.SymbolToEntityMap.ContainsKey(targetTypeOne))
                    {
                        var targetEntity = erModel.SymbolToEntityMap[targetTypeOne];
                        if (!targetEntity.Relationships.Any(r => r.TargetEntityName == sourceEntity.Name))
                        {
                            sourceEntity.Relationships.Add(new ErRelationship { TargetEntityName = targetTypeOne.Name, Type = "many-to-one" });
                        }
                    }
                }
            }
            return erModel;
        }

        private async IAsyncEnumerable<INamedTypeSymbol> GetAllTypes(INamespaceSymbol namespaceSymbol)
        {
            foreach (var type in namespaceSymbol.GetTypeMembers())
            {
                yield return type;
            }
            foreach (var childNamespace in namespaceSymbol.GetNamespaceMembers())
            {
                await foreach (var type in GetAllTypes(childNamespace))
                {
                    yield return type;
                }
            }
        }

        private void FindAndRegisterMSBuild()
        {
            if (_isMSBuildRegistered) return;
            try
            {
                string dotnetExePath = null;
                foreach (var path in Environment.GetEnvironmentVariable("PATH").Split(Path.PathSeparator))
                {
                    var fullPath = Path.Combine(path, "dotnet.exe");
                    if (File.Exists(fullPath))
                    {
                        dotnetExePath = fullPath;
                        break;
                    }
                }
                if (dotnetExePath == null) throw new FileNotFoundException("Не удалось найти dotnet.exe");

                var dotnetRoot = Path.GetDirectoryName(dotnetExePath);
                var sdkRoot = Path.Combine(dotnetRoot, "sdk");
                if (!Directory.Exists(sdkRoot)) throw new DirectoryNotFoundException($"Папка .NET SDK не найдена: {sdkRoot}");

                var latestSdkPath = Directory.GetDirectories(sdkRoot).Where(dir => Path.GetFileName(dir).StartsWith("8.")).Max();
                if (latestSdkPath == null) throw new DirectoryNotFoundException("Не найдено .NET 8 SDK.");

                MSBuildLocator.RegisterMSBuildPath(latestSdkPath);
                _isMSBuildRegistered = true;
                Debug.WriteLine($"УСПЕХ! Зарегистрирован MSBuild: {latestSdkPath}");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"КРИТИЧЕСКАЯ ОШИБКА MSBuild: {ex.Message}");
                throw;
            }
        }
    }
}