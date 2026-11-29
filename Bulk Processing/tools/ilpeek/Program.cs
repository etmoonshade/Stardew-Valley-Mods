// Print the IL of one method in an assembly, with metadata tokens resolved to names.
//
// Written to settle a single question that decides how much a C# rewrite could reuse:
// does StardewValley.Objects.Cask.OutputCask require the machine to BE a Cask? That is
// not answerable from a signature, and guessing at it would have shaped the design of a
// rewrite on an assumption.
//
// The opcode table is built by reflecting over System.Reflection.Emit.OpCodes rather
// than typed out by hand, so operand lengths cannot be wrong.
//
// usage: ilpeek <assembly path> <full type name> <method name>
//        ilpeek "C:/.../Stardew Valley.dll" StardewValley.Objects.Cask OutputCask

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.Loader;

namespace IlPeek
{
    internal static class Program
    {
        private static readonly Dictionary<short, OpCode> Opcodes = BuildOpcodeTable();

        private static Dictionary<short, OpCode> BuildOpcodeTable()
        {
            var table = new Dictionary<short, OpCode>();
            foreach (FieldInfo field in typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                if (field.GetValue(null) is OpCode op)
                    table[op.Value] = op;
            }
            return table;
        }

        private static int Main(string[] args)
        {
            if (args.Length < 3)
            {
                Console.Error.WriteLine("usage: ilpeek <assembly> <type> <method>");
                return 2;
            }

            string assemblyPath = Path.GetFullPath(args[0]);
            string typeName = args[1];
            string methodName = args[2];

            // Resolve the game's other assemblies out of the same folder.
            string dir = Path.GetDirectoryName(assemblyPath);
            AssemblyLoadContext.Default.Resolving += (context, name) =>
            {
                string candidate = Path.Combine(dir, name.Name + ".dll");
                return File.Exists(candidate) ? context.LoadFromAssemblyPath(candidate) : null;
            };

            Assembly assembly = Assembly.LoadFrom(assemblyPath);
            Type type = assembly.GetType(typeName);
            if (type == null)
            {
                Console.Error.WriteLine($"no such type: {typeName}");
                return 1;
            }

            const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic
                                     | BindingFlags.Static | BindingFlags.Instance
                                     | BindingFlags.DeclaredOnly;

            // Constructors are not in GetMethods - they come back from GetConstructors, under
            // the metadata name ".ctor" (or ".cctor" for a static one). Worth the branch:
            // Stardew parses several data assets in a constructor, CraftingRecipe's display
            // name among them, and without this the one method you most want to read is the
            // one the tool cannot see.
            bool wantCtor = methodName is ".ctor" or "ctor" or ".cctor" or "cctor";

            MethodBase[] matches = wantCtor
                ? type.GetConstructors(All)
                      .Where(c => c.IsStatic == methodName.Contains("cctor"))
                      .ToArray<MethodBase>()
                : type.GetMethods(All).Where(m => m.Name == methodName).ToArray<MethodBase>();

            if (matches.Length == 0)
            {
                Console.Error.WriteLine($"no such method: {typeName}.{methodName}");
                Console.Error.WriteLine("methods declared on that type:");
                foreach (MethodInfo m in type.GetMethods(All).OrderBy(m => m.Name))
                    Console.Error.WriteLine("  " + m.Name);
                if (type.GetConstructors(All).Length > 0)
                    Console.Error.WriteLine("  .ctor  (pass \".ctor\" to read the constructors)");
                return 1;
            }

            foreach (MethodBase method in matches)
            {
                Console.WriteLine(new string('=', 78));
                Console.WriteLine(Signature(method));
                Console.WriteLine(new string('=', 78));
                Dump(method);
                Console.WriteLine();
            }
            return 0;
        }

        private static string Signature(MethodBase method)
        {
            string parameters = string.Join(", ", method.GetParameters().Select(p =>
                (p.IsOut ? "out " : p.ParameterType.IsByRef ? "ref " : "")
                + Short(p.ParameterType) + " " + p.Name));

            // A constructor has no ReturnType to read, so it is spelled the way the IL does.
            string returns = method is MethodInfo info ? Short(info.ReturnType) : "void";

            return $"{(method.IsStatic ? "static " : "")}{returns} "
                   + $"{method.DeclaringType.Name}.{method.Name}({parameters})";
        }

        private static string Short(Type t)
        {
            if (t == null)
                return "?";
            string name = t.IsByRef ? t.GetElementType().Name : t.Name;
            return name;
        }

        private static void Dump(MethodBase method)
        {
            MethodBody body = method.GetMethodBody();
            if (body == null)
            {
                Console.WriteLine("  (no managed body)");
                return;
            }

            byte[] il = body.GetILAsByteArray();
            Module module = method.Module;
            Type[] typeArgs = method.DeclaringType.IsGenericType
                ? method.DeclaringType.GetGenericArguments()
                : Type.EmptyTypes;

            int i = 0;
            while (i < il.Length)
            {
                int offset = i;
                short code = il[i++];
                if (code == 0xFE)
                    code = (short)(0xFE00 | il[i++]);

                if (!Opcodes.TryGetValue(code, out OpCode op))
                {
                    Console.WriteLine($"  IL_{offset:X4}  <unknown 0x{code:X2}>");
                    continue;
                }

                string operand = "";
                switch (op.OperandType)
                {
                    case OperandType.InlineNone:
                        break;

                    case OperandType.ShortInlineBrTarget:
                        operand = $"IL_{offset + 2 + (sbyte)il[i]:X4}";
                        i += 1;
                        break;
                    case OperandType.ShortInlineI:
                    case OperandType.ShortInlineVar:
                        operand = il[i].ToString();
                        i += 1;
                        break;

                    case OperandType.InlineVar:
                        operand = BitConverter.ToUInt16(il, i).ToString();
                        i += 2;
                        break;

                    case OperandType.InlineBrTarget:
                        operand = $"IL_{offset + 5 + BitConverter.ToInt32(il, i):X4}";
                        i += 4;
                        break;
                    case OperandType.InlineI:
                        operand = BitConverter.ToInt32(il, i).ToString();
                        i += 4;
                        break;
                    case OperandType.ShortInlineR:
                        operand = BitConverter.ToSingle(il, i).ToString();
                        i += 4;
                        break;

                    case OperandType.InlineI8:
                        operand = BitConverter.ToInt64(il, i).ToString();
                        i += 8;
                        break;
                    case OperandType.InlineR:
                        operand = BitConverter.ToDouble(il, i).ToString();
                        i += 8;
                        break;

                    case OperandType.InlineSwitch:
                        int count = BitConverter.ToInt32(il, i);
                        i += 4 + (4 * count);
                        operand = $"<{count} targets>";
                        break;

                    default:
                        operand = Resolve(module, op, BitConverter.ToInt32(il, i), typeArgs);
                        i += 4;
                        break;
                }

                Console.WriteLine($"  IL_{offset:X4}  {op.Name,-12} {operand}");
            }
        }

        private static string Resolve(Module module, OpCode op, int token, Type[] typeArgs)
        {
            try
            {
                switch (op.OperandType)
                {
                    case OperandType.InlineType:
                        return module.ResolveType(token, typeArgs, null).FullName;
                    case OperandType.InlineMethod:
                        MethodBase m = module.ResolveMethod(token, typeArgs, null);
                        return $"{m.DeclaringType?.FullName}::{m.Name}";
                    case OperandType.InlineField:
                        FieldInfo f = module.ResolveField(token, typeArgs, null);
                        return $"{f.DeclaringType?.FullName}::{f.Name}";
                    case OperandType.InlineString:
                        return "\"" + module.ResolveString(token) + "\"";
                    case OperandType.InlineTok:
                        return module.ResolveMember(token, typeArgs, null)?.Name ?? token.ToString("X8");
                    default:
                        return token.ToString("X8");
                }
            }
            catch (Exception ex)
            {
                return $"<token {token:X8}: {ex.GetType().Name}>";
            }
        }
    }
}
