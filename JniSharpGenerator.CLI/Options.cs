using JniSharpGenerator.CLI.Exceptions;

namespace JniSharpGenerator.CLI
{
    internal class Options(bool generateAccessors, bool saveToFile, string destination, string? jarPath, List<string> classes, IReadOnlyList<string> unknownOptions)
    {
        private static readonly string[] classpathOptions = ["--class-path", "-classpath", "-cp"];
        public bool GenerateAccessors => generateAccessors;
        public bool SaveToFile => saveToFile;
        public string Destination => destination;
        public string? JarPath => jarPath;
        public List<string> Classes => classes;
        public IReadOnlyList<string> UnknownOptions => unknownOptions;

        public static Options Parse(string[] args)
        {
            bool generateAccessors = false;
            bool saveToFile = false;
            string destination = string.Empty;
            string? jarPath = null;
            List<string> classes = [];

            List<string> unknownOptions = [];

            if (args[0].EndsWith(".jar"))
            {
                jarPath = args[0];
                if (2 <= args.Length)
                    classes.AddRange(args[1..]);

                return new(generateAccessors, saveToFile, destination, jarPath, classes, []);
            }
            else if (args[0].EndsWith(".class"))
                return new(generateAccessors, saveToFile, destination, jarPath, [..args], []);

            for (int i = 0; i < args.Length; i++)
            {
                if (!generateAccessors && args[i] == "-a")
                    generateAccessors = true;
                else if (!saveToFile && args[i] == "-s")
                    saveToFile = true;
                else if (args[i] == "-d")
                {
                    if (args.Length == (i + 1))
                        unknownOptions.Add(args[i]);
                    else
                        destination = args[++i];
                }
                else if (classpathOptions.Contains(args[i]))
                {
                    if (args[i + 1].EndsWith(".jar"))
                    {
                        jarPath = args[i+1];
                        if (args.Length > i + 2)
                            classes.AddRange(args[(i + 2)..]);
                    }
                    else if (args[i + 1].EndsWith(".class"))
                        classes.AddRange(args[(i + 1)..]);
                    else throw new CommandLineException("Invalid file format");
                    
                    break;
                }
                else
                    unknownOptions.Add(args[i]);
            }

            return new(generateAccessors, saveToFile, destination, jarPath, classes, unknownOptions.AsReadOnly());
        }
    }
}
