using System;
using System.Buffers.Binary;
using System.IO;
using System.Linq;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using ProjectRimFactory.Storage;
using Xunit;

namespace ProjectRimFactory.PerformanceTests;

public class ColdStorageTickTests
{
    [Fact]
    public void PoweredColdStorageDoesNotCallTheContentsTickInsideBuildingTick()
    {
        using var assembly = new PEReader(File.OpenRead(typeof(FuzzySearch).Assembly.Location));
        var metadata = assembly.GetMetadataReader();
        var coldStorage = metadata.TypeDefinitions.Select(metadata.GetTypeDefinition)
            .Single(type => metadata.GetString(type.Name) == "Building_ColdStoragePowered");
        var tick = coldStorage.GetMethods().Select(metadata.GetMethodDefinition)
            .Single(method => metadata.GetString(method.Name) == "Tick");
        var code = assembly.GetMethodBody(tick.RelativeVirtualAddress).GetILBytes();
        var doTickReferences = metadata.MemberReferences
            .Where(handle => metadata.GetString(metadata.GetMemberReference(handle).Name) == "DoTick")
            .Select(handle => MetadataTokens.GetToken(handle)).ToHashSet();

        for (int i = 0; i + sizeof(int) < code.Length; i++)
        {
            if (code[i] is not (0x28 or 0x6f)) continue; // call or callvirt
            Assert.DoesNotContain(BinaryPrimitives.ReadInt32LittleEndian(code.AsSpan(i + 1)), doTickReferences);
        }
    }
}
