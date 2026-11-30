using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace GetFunctionNames
{
    class Program
    {
        static void Main(string[] args)
        {
            if (string.IsNullOrEmpty(args[0]) || string.IsNullOrEmpty(args[1]))
            {
                Console.WriteLine("パスを指定してください。");
                return;
            }

            string folderPath = args[0];
            string outputPath = args[1];

            using (StreamWriter writer = new StreamWriter(outputPath, false))
            {
                foreach (string filePath in Directory.GetFiles(folderPath, "*.cs", SearchOption.AllDirectories))
                {
                    string sourceCode = File.ReadAllText(filePath);
                    var root = CSharpSyntaxTree.ParseText(sourceCode).GetRoot();

                    writer.WriteLine("[" + Path.GetFileName(filePath) + "]");

                    foreach (var method in root.DescendantNodes().OfType<MethodDeclarationSyntax>())
                    {
                        writer.WriteLine(method.Identifier.Text);
                    }

                    writer.WriteLine();
                }
            }

        }
    }
}
