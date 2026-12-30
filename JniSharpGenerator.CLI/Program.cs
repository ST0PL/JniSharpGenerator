using JClassParser.JSpec.ClassFile;
using JClassParser.JSpec.ClassFile.Readers;
using JniSharpGenerator.CLI.Exceptions;
using System.IO.Compression;

namespace JniSharpGenerator.CLI
{
    internal class Program
    {
        static void Main(string[] args)
        {
            if(args.Length < 1)
            {
                WriteUsage();
                return;
            }

            Options options;
            try
            {
                options = Options.Parse(args);
            }
            catch (CommandLineException e) { Console.Write("Error: " + e.Message); return; }

            if(options.UnknownOptions.Count > 0)
            {
                Console.WriteLine(string.Join("\n", options.UnknownOptions.Select(o => $"Error: unknown option: {o}")));
                WriteUsage();
                return;
            }

            List<ClassFile> klasses;

            try
            {
                klasses = [.. GetClasses(options)];
            } catch(ClassNotFoundException e) { Console.Write("Error: " + e.Message); return; }

            if (options.SaveToFile)
                klasses.ForEach(k => SaveClass(k, options));
            else
                klasses.ForEach(k => PrintClass(k, options));
        }

        static List<ClassFile> GetClasses(Options options)
        {
            List<ClassFile> result = [];

            if (string.IsNullOrWhiteSpace(options.JarPath))
            {
                foreach (var klass in options.Classes)
                    result.Add(ClassReader.Read(File.ReadAllBytes(klass)));
                
                return result;
            }

            using var fs = new FileStream(options.JarPath, FileMode.Open);
            using var zip = new ZipArchive(fs);

            if (options.Classes.Count < 1)
            {
                foreach (var entry in zip.Entries.Where(e => e.Name.EndsWith(".class")))
                {
                    using var ms = new MemoryStream();
                    using var zs = entry.Open();

                    zs.CopyTo(ms);

                    result.Add(ClassReader.Read(ms.ToArray()));
                }

                return result;
            }

            foreach (var klass in options.Classes)
            {
                string entryName = klass;

                if (!klass.EndsWith(".class"))
                    entryName = entryName.Replace(".", "/") + ".class";
                var entry = zip.GetEntry(entryName) ?? throw new ClassNotFoundException($"{entryName} not found in {options.JarPath}.");

                using var ms = new MemoryStream();
                using var zs = entry!.Open();
                zs.CopyTo(ms);


                result.Add(ClassReader.Read(ms.ToArray()));
            }

            return result;
        }

        static void SaveClass(ClassFile klass, Options options)
        {
            var splitted = klass.ThisClass.Split("/");
            string package = string.Join(@"\", splitted.SkipLast(1));
            string directory = string.IsNullOrWhiteSpace(options.Destination) ? (string.IsNullOrWhiteSpace(package) ? Directory.GetCurrentDirectory() : package) : options.Destination;
            string fileName = $"{splitted[^1]}.cs";

            try
            {
                Directory.CreateDirectory(directory);
                string path = Path.Combine(directory, fileName);

                File.WriteAllText(path, Syntax.GetSharpClassDefinition(klass, options.GenerateAccessors));
                Console.WriteLine($"Class \"{path}\" was successfully saved.");
            }
            catch(Exception ex) { Console.WriteLine("Error: " + ex.Message); }
        }

        static void PrintClass(ClassFile klass, Options options)
            => Console.WriteLine(Syntax.GetSharpClassDefinition(klass, options.GenerateAccessors));

        static void WriteUsage()
        {
            Console.WriteLine(
                "Usage: JniSharpGenerator <options>" +
                "\nWhere possible options include:" +
                "\n  -a                               Generate field accessors" +
                "\n  -s                               Save classes to files" +
                "\n  -d <directory>                   Specify where to place generated source files" +
                "\n  --class-path <path>              Specify where to find user class files" +
                "\n  -classpath <path>                Specify where to find user class files" +
                "\n  -cp <path>                       Specify where to find user class files");
        }
    }
}
