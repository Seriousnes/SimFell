// Bundles the runtime's files of a published browser app (src/FellowshipSim.Web), as the release workflow does for the
// site: one request for the runtime's files in place of one per file, and one file with one hash to check.
//
//     <wwwroot>/_framework/simfell.<SHA-256 of the file>.tar.gz
//
// The bundle is a gzipped ustar of every file under _framework the .NET runtime takes as bytes: the assemblies, the
// native runtime and the ICU data, each under its path there. The runtime's scripts stay files, since the runtime
// imports them by address. The bundled files and their compressed copies go from the folder, and index.html's
// simfell-bundle meta gets the bundle's address: wwwroot/splash.js and sim/worker.js load the runtime from it
// (wwwroot/bundle.js).
//
//     dotnet publish src/FellowshipSim.Web -c Release -p:RunAOTCompilation=true -o publish
//     dotnet run tools/bundle-browser-app.cs -- publish/wwwroot
using System.Formats.Tar;
using System.IO.Compression;
using System.Security.Cryptography;

if (args.Length != 1) throw new ArgumentException("Usage: dotnet run tools/bundle-browser-app.cs -- <the publish's wwwroot>");
string site = Path.GetFullPath(args[0]);
string framework = Path.Combine(site, "_framework");
string indexPath = Path.Combine(site, "index.html");

// index.html's own line (src/FellowshipSim.Web/wwwroot/index.html).
const string EmptyMeta = "<meta name=\"simfell-bundle\" content=\"\" />";
string index = File.ReadAllText(indexPath);
if (!index.Contains(EmptyMeta, StringComparison.Ordinal))
    throw new InvalidOperationException($"{indexPath} has no empty simfell-bundle meta: the folder has a bundle already, or is not the browser app's.");

// Scripts are imported by address; .br and .gz are the publish's compressed copies, which GitHub Pages does not serve.
string[] files = [.. Directory.EnumerateFiles(framework, "*", SearchOption.AllDirectories)
    .Where(f => Path.GetExtension(f) is not (".js" or ".br" or ".gz"))
    .Order(StringComparer.Ordinal)];
if (files.Length == 0) throw new InvalidOperationException($"{framework} has no runtime files to bundle.");

// The same files give the same bundle and hash: sorted names, one fixed time.
using var bundle = new MemoryStream();
using (var gzip = new GZipStream(bundle, CompressionLevel.SmallestSize, leaveOpen: true))
using (var tar = new TarWriter(gzip, TarEntryFormat.Ustar))
{
    foreach (string file in files)
    {
        using var data = File.OpenRead(file);
        tar.WriteEntry(new UstarTarEntry(TarEntryType.RegularFile, Path.GetRelativePath(framework, file).Replace('\\', '/'))
        {
            DataStream = data,
            ModificationTime = DateTimeOffset.UnixEpoch,
        });
    }
}

byte[] bytes = bundle.ToArray();
string name = $"simfell.{Convert.ToHexStringLower(SHA256.HashData(bytes))}.tar.gz";
File.WriteAllBytes(Path.Combine(framework, name), bytes);

long raw = 0;
foreach (string file in files)
{
    raw += new FileInfo(file).Length;
    File.Delete(file);
    File.Delete(file + ".br");
    File.Delete(file + ".gz");
}

File.WriteAllText(indexPath, index.Replace(EmptyMeta, $"<meta name=\"simfell-bundle\" content=\"_framework/{name}\" />", StringComparison.Ordinal));
// The publish's compressed copies of index.html are of the page before the bundle.
File.Delete(indexPath + ".br");
File.Delete(indexPath + ".gz");

Console.WriteLine($"_framework/{name}: {files.Length} files, {raw:N0} bytes as {bytes.Length:N0}");
