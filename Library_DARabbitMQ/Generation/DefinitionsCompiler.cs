using System;
using System.CodeDom.Compiler;
using System.IO;

using Microsoft.CSharp;

namespace Library_DARabbitMQ.Generation
{
    /// <summary>
    /// Compiles the generated source with the CodeDom C# compiler of the .NET Framework (C# 5).
    /// </summary>
    internal static class DefinitionsCompiler
    {
        /// <summary>
        /// Compiles <paramref name="source"/> into the library <paramref name="outputPath"/>. The assembly name is the
        /// file name of <paramref name="outputPath"/> without extension. Never throws: a compiler failure is reported
        /// in <see cref="CompilationResult.Errors"/>.
        /// </summary>
        public static CompilationResult Compile(string source, string outputPath)
        {
            var result = new CompilationResult();
            try
            {
                string directory = Path.GetDirectoryName(Path.GetFullPath(outputPath));
                Directory.CreateDirectory(directory);

                using (var provider = new CSharpCodeProvider())
                {
                    var parameters = new CompilerParameters
                    {
                        GenerateExecutable = false,
                        GenerateInMemory = false,
                        IncludeDebugInformation = false,
                        TreatWarningsAsErrors = false,
                        OutputAssembly = outputPath,
                        CompilerOptions = "/optimize+",
                        TempFiles = new TempFileCollection(directory, false)
                    };
                    parameters.ReferencedAssemblies.Add("mscorlib.dll");
                    parameters.ReferencedAssemblies.Add("System.dll");
                    // HashSet<string> of SWAP_<A>
                    parameters.ReferencedAssemblies.Add("System.Core.dll");

                    CompilerResults compiled = provider.CompileAssemblyFromSource(parameters, source);
                    foreach (CompilerError error in compiled.Errors)
                    {
                        string text = "Line " + error.Line + ", " + error.ErrorNumber + ": " + error.ErrorText;
                        if (error.IsWarning)
                            result.Warnings.Add(text);
                        else
                            result.Errors.Add(text);
                    }
                    result.Success = result.Errors.Count == 0 && compiled.NativeCompilerReturnValue == 0 &&
                                     File.Exists(outputPath);
                    if (!result.Success && result.Errors.Count == 0)
                        result.Errors.Add("The compiler returned " + compiled.NativeCompilerReturnValue + ".");
                }
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Errors.Add(ex.GetType().Name + ": " + ex.Message);
            }
            return result;
        }
    }
}
