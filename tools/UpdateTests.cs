// Compile alongside src/*.cs with /main:Tidy.UpdateTests in a clean test directory.
// The fixture is the signed update.txt and EXE from the same checkout.
using System;
using System.IO;
using System.Security.Cryptography;

partial class Tidy
{
    class UpdateTests
    {
        static void Expect(bool ok, string test)
        {
            if (!ok) throw new Exception(test);
            Console.WriteLine("PASS " + test);
        }

        static void Reject(Func<string, int, byte[]> read, string test)
        {
            try { Check(read, new Version(0, 0, 0, 0)); }
            catch (CryptographicException) { Console.WriteLine("PASS " + test); return; }
            catch (IOException) { Console.WriteLine("PASS " + test); return; }
            catch (InvalidDataException) { Console.WriteLine("PASS " + test); return; }
            throw new Exception(test);
        }

        public static int Main()
        {
            Func<string, int, byte[]> read = (file, limit) => File.ReadAllBytes(file);
            var newer = Check(read, new Version(0, 0, 0, 0));
            Expect(newer.version == Current, "signed upgrade");
            Func<string, int, byte[]> metadata = delegate(string file, int limit) {
                if (file != "update.txt") throw new Exception("unexpected binary download");
                return read(file, limit);
            };
            Expect(Check(metadata, Current) == null, "same version");
            Expect(Check(metadata, new Version(65535, 0, 0, 0)) == null, "downgrade refused");
            Reject(delegate(string file, int limit) {
                var bytes = metadata(file, limit);
                bytes[0] ^= 1;
                return bytes;
            }, "altered version");
            Reject(delegate(string file, int limit) {
                var bytes = read(file, limit);
                if (file.EndsWith(".exe")) bytes[1024] ^= 1;
                return bytes;
            }, "altered binary");
            Reject((file, limit) => new byte[0], "empty metadata");
            Reject(delegate { throw new IOException(); }, "offline");
            return 0;
        }
    }
}
