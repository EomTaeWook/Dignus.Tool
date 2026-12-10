using JsonToCSharp.Models;
using Shared;
using Shared.Interfaces;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace JsonToCSharp
{
    internal class CSharpGenerator
    {
        private const string Tab = "    ";
        private const string GeneratedTemplateContainerLoad = "{2}<{0}>.Load(path, \"{1}.json\", deserializer);";
        private const string GeneratedTemplateContainerLoadToFunc = "{2}<{0}>.Load(\"{1}.json\", funcLoadJson, deserializer);";
        private const string GeneratedTemplateContainerMakeRefTemplate = "{1}<{0}>.Link{2}References();";
        private const string GeneratedTemplateContainerCombine = "{1}<{0}>.Combine();";

        private readonly GeneratorConfiguration _generatorConfiguration;

        private readonly Dictionary<string, string> _addedTemplate = new Dictionary<string, string>();
        private readonly Dictionary<string, string> _jsonFileNameToMap = new Dictionary<string, string>();
        private readonly EnumContainer _enumContainer;
        private readonly ICSharpTemplateFormat _csharpTemplateFormat;
        public CSharpGenerator(GeneratorConfiguration generatorConfiguration, EnumContainer enumContainer)
        {
            this._generatorConfiguration = generatorConfiguration;
            this._enumContainer = enumContainer;
            _csharpTemplateFormat = _generatorConfiguration.CSharpTemplateFormat;
        }
        public void Read(string path)
        {
            var json = File.ReadAllText(path);

            var fileName = Path.GetFileNameWithoutExtension(path);

            List<Define> defines = JsonHelper.Deserialize<List<Define>>(json);

            var templateName = fileName + _generatorConfiguration.ClassNameSuffix;

            var templateString = GetTemplateString(templateName, defines);

            _addedTemplate.Add(templateName, templateString);
            _jsonFileNameToMap.Add(templateName, fileName);
        }
        public void Generate()
        {
            var baseTemplateContent = MakeBaseTemplate();
            var templateContainerContent = MakeTemplateContainer();
            var loaderContent = MakeTemplateLoader();

            var outputDirectory = new DirectoryInfo(_generatorConfiguration.GeneratedPath);
            if (outputDirectory.Exists == false)
            {
                outputDirectory.Create();
            }
            var existingFiles = outputDirectory.GetFiles();
            var fileNameComparer = StringComparer.Ordinal;
            if (OperatingSystem.IsWindows() == true)
            {
                fileNameComparer = StringComparer.OrdinalIgnoreCase;
            }

            var generatedFileNames = new HashSet<string>(fileNameComparer);
            generatedFileNames.Add(ExportGeneratedFile("Base" + _generatorConfiguration.ClassNameSuffix, baseTemplateContent));
            generatedFileNames.Add(ExportGeneratedFile(_generatorConfiguration.ContainerClassName, templateContainerContent));
            foreach (var template in _addedTemplate)
            {
                generatedFileNames.Add(ExportGeneratedFile(template.Key, template.Value));
            }
            generatedFileNames.Add(ExportGeneratedFile(_generatorConfiguration.LoaderClassName, loaderContent));

            foreach (var existingFile in existingFiles)
            {
                if (generatedFileNames.Contains(existingFile.Name) == true)
                {
                    continue;
                }
                if (_addedTemplate.ContainsKey(Path.GetFileNameWithoutExtension(existingFile.Name)) == true)
                {
                    continue;
                }
                existingFile.Delete();
            }
        }

        private string MakeBaseTemplate()
        {
            return TemplateParse.Parse(_csharpTemplateFormat.TemplateBaseFormat,
                _generatorConfiguration.Namespace,
                _generatorConfiguration.BaseClassName,
                _generatorConfiguration.ClassNameSuffix);
        }

        private string MakeTemplateContainer()
        {
            return TemplateParse.Parse(_csharpTemplateFormat.TemplateContainerFormat,
                _generatorConfiguration.Namespace,
                _generatorConfiguration.BaseClassName,
                _generatorConfiguration.ContainerClassName,
                _generatorConfiguration.ClassNameSuffix);
        }

        private string MakeTemplateLoader()
        {
            StringBuilder sb = new StringBuilder();
            foreach (var item in _generatorConfiguration.UsingNamespace)
            {
                sb.AppendLine(item);
            }
            sb.AppendLine();
            sb.AppendLine($"namespace {_generatorConfiguration.Namespace}");
            sb.AppendLine($"{{");

            sb.AppendLine($"{Tab}public interface {_generatorConfiguration.DeserializerInterfaceName}");
            sb.AppendLine($"{Tab}{{");
            sb.AppendLine($"{Tab}{Tab}IEnumerable<T> Deserialize<T>(string json) where T : {_generatorConfiguration.BaseClassName}, new();");
            sb.AppendLine($"{Tab}}}");

            sb.AppendLine($"{Tab}public partial class {_generatorConfiguration.LoaderClassName}");
            sb.AppendLine($"{Tab}{{");
            sb.AppendLine($"{Tab}{Tab}public static void Load(string path, {_generatorConfiguration.DeserializerInterfaceName} deserializer)");
            sb.AppendLine($"{Tab}{Tab}{{");
            foreach (var item in _addedTemplate)
            {
                sb.Append($"{Tab}{Tab}{Tab}");
                var jsonFileName = _jsonFileNameToMap[item.Key];
                sb.AppendLine($"{string.Format(GeneratedTemplateContainerLoad, item.Key, jsonFileName, _generatorConfiguration.ContainerClassName)}");
            }
            sb.AppendLine($"{Tab}{Tab}}}");
            sb.AppendLine($"{Tab}{Tab}public static void Load(Func<string, string> funcLoadJson, {_generatorConfiguration.DeserializerInterfaceName} deserializer)");
            sb.AppendLine($"{Tab}{Tab}{{");
            foreach (var item in _addedTemplate)
            {
                sb.Append($"{Tab}{Tab}{Tab}");
                var jsonFileName = _jsonFileNameToMap[item.Key];
                sb.AppendLine($"{string.Format(GeneratedTemplateContainerLoadToFunc, item.Key, jsonFileName, _generatorConfiguration.ContainerClassName)}");
            }
            sb.AppendLine($"{Tab}{Tab}}}");
            sb.AppendLine($"{Tab}{Tab}public static void Initialize{_generatorConfiguration.ClassNameSuffix}s()");
            sb.AppendLine($"{Tab}{Tab}{{");
            foreach (var item in _addedTemplate)
            {
                sb.Append($"{Tab}{Tab}{Tab}");
                sb.AppendLine($"{string.Format(GeneratedTemplateContainerMakeRefTemplate, item.Key, _generatorConfiguration.ContainerClassName, _generatorConfiguration.ClassNameSuffix)}");
            }
            sb.AppendLine();
            foreach (var item in _addedTemplate)
            {
                sb.Append($"{Tab}{Tab}{Tab}");
                sb.AppendLine($"{string.Format(GeneratedTemplateContainerCombine, item.Key, _generatorConfiguration.ContainerClassName)}");
            }

            sb.AppendLine($"{Tab}{Tab}}}");
            sb.AppendLine($"{Tab}}}");
            sb.AppendLine($"}}");
            return sb.ToString();
        }

        private string GetTemplateString(string className, List<Define> defines)
        {
            VariablesContainer variablesContainer = new VariablesContainer(_enumContainer);
            variablesContainer.Build(defines);

            ClassGenerator classGenerator = new ClassGenerator(_csharpTemplateFormat,
                _generatorConfiguration.UsingNamespace,
                _generatorConfiguration.Namespace,
                className,
                _generatorConfiguration.ClassNameSuffix,
                _generatorConfiguration.BaseClassName,
                _generatorConfiguration.ContainerClassName,
                variablesContainer);

            return classGenerator.Build();

        }

        private string ExportGeneratedFile(string generatedName, string content)
        {
            var fileName = $"{generatedName}.cs";
            var fullPath = Path.Combine(_generatorConfiguration.GeneratedPath, fileName);

            ExportFile(fullPath, content);
            return fileName;
        }
        private void ExportFile(string fullPath, string content)
        {
            Console.ForegroundColor = ConsoleColor.Gray;
            Console.WriteLine($"{fullPath} 파일 생성");

            File.WriteAllText(fullPath, content, Encoding.UTF8);
        }
    }
}
