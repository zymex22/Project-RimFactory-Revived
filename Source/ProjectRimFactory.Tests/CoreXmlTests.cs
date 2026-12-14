using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml;
using System.Xml.Linq;
using Xunit;

namespace ProjectRimFactory.Tests
{
    public class CoreXmlTests
    {
        private const string DroneStationClass = "ProjectRimFactory.Drones.Building_DroneStationRefuelable";
        private const string DroneStationExtension = "ProjectRimFactory.Drones.DefModExtension_DroneStation";

        private static readonly string ModRoot = typeof(CoreXmlTests).Assembly
            .GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(attribute => attribute.Key == "ModRoot").Value;

        public static IEnumerable<object[]> SupportedVersions =>
            XDocument.Load(Path.Combine(ModRoot, "About", "About.xml")).Root
                .Element("supportedVersions").Elements("li")
                .Select(version => new object[] { version.Value.Trim() });

        [Theory]
        [InlineData("Defs", "Defs")]
        [InlineData("Patches", "Patch")]
        public void CoreXmlHasTheExpectedRoot(string section, string expectedRoot)
        {
            var files = LoadFolders().Elements().Elements("li").Select(FolderPath).Distinct()
                .SelectMany(folder => XmlFiles(Path.Combine(folder, section)));
            var errors = new List<string>();

            foreach (string file in files)
            {
                string relativePath = Path.GetRelativePath(ModRoot, file);
                try
                {
                    var root = XDocument.Load(file).Root.Name;
                    if (root != expectedRoot)
                    {
                        errors.Add($"{relativePath}: expected <{expectedRoot}>, found <{root}>.");
                    }
                }
                catch (XmlException error)
                {
                    errors.Add($"{relativePath}: {error.Message}");
                }
            }

            Assert.True(errors.Count == 0, string.Join(Environment.NewLine, errors));
        }

        [Theory]
        [MemberData(nameof(SupportedVersions))]
        public void CoreDroneDefsAreWiredTogether(string version)
        {
            var defs = CoreDefs(version);
            var drone = RequireDef(defs, "ThingDef", "PRFDrone");
            Assert.Equal("ProjectRimFactory.Drones.Pawn_Drone", ThingClass(defs, drone));
            Assert.Equal("PRFDrone", Value(RequireDef(defs, "PawnKindDef", "PRFDroneKind").Element("race")));

            var race = drone.Element("race");
            RequireDef(defs, "ThinkTreeDef", Value(race?.Element("thinkTreeMain")));
            RequireDef(defs, "ThinkTreeDef", Value(race?.Element("thinkTreeConstant")));

            Assert.Equal("ProjectRimFactory.Drones.AI.JobDriver_ReturnToStation",
                Value(RequireDef(defs, "JobDef", "PRFDrone_ReturnToStation").Element("driverClass")));
            Assert.Equal("ProjectRimFactory.Drones.AI.JobDriver_SelfTerminate",
                Value(RequireDef(defs, "JobDef", "PRFDrone_SelfTerminate").Element("driverClass")));

            foreach (string name in new[] { "PRF_MiniHelper", "PRF_MiniDroneColumn" })
            {
                var station = RequireDef(defs, "ThingDef", name);
                Assert.Equal(DroneStationClass, ThingClass(defs, station));
                Assert.Contains(station.Elements("modExtensions").Elements("li"),
                    extension => (string)extension.Attribute("Class") == DroneStationExtension);
            }
        }

        [Theory]
        [MemberData(nameof(SupportedVersions))]
        public void CoreStorageDefsUseTheirStorageClasses(string version)
        {
            var defs = CoreDefs(version);
            var crate = RequireDef(defs, "ThingDef", "PRF_WoodCrate_I");
            Assert.Equal("ProjectRimFactory.Storage.Building_Crate", ThingClass(defs, crate));

            var digitalStorage = RequireDef(defs, "ThingDef", "PRF_DigitalStorageUnit_I");
            Assert.Equal("ProjectRimFactory.Storage.Building_MassStorageUnitPowered", ThingClass(defs, digitalStorage));
            Assert.Contains(digitalStorage.Elements("modExtensions").Elements("li"),
                extension => (string)extension.Attribute("Class") ==
                    "ProjectRimFactory.Storage.Editables.DefModExtension_CanUseStorageIOPorts");

            var port = RequireDef(defs, "ThingDef", "PRF_IOPort_I");
            Assert.Equal("ProjectRimFactory.Storage.Building_StorageUnitIOPort", ThingClass(defs, port));
        }

        private static XElement LoadFolders() => XDocument.Load(Path.Combine(ModRoot, "LoadFolders.xml")).Root;

        private static string FolderPath(XElement folder) => Path.Combine(ModRoot, Value(folder).TrimStart('/'));

        private static IEnumerable<string> XmlFiles(string directory) => Directory.Exists(directory)
            ? Directory.EnumerateFiles(directory, "*.xml", SearchOption.AllDirectories)
            : Array.Empty<string>();

        private static XElement[] CoreDefs(string version)
        {
            var files = new Dictionary<string, string>(StringComparer.Ordinal);
            var folders = Assert.Single(LoadFolders().Elements($"v{version}")).Elements("li");

            // A later load folder replaces an earlier file at the same relative path.
            foreach (string folder in folders.Where(entry => !entry.HasAttributes).Select(FolderPath))
            {
                string defsPath = Path.Combine(folder, "Defs");
                foreach (string file in XmlFiles(defsPath))
                {
                    files[Path.GetRelativePath(defsPath, file)] = file;
                }
            }

            return files.Values.SelectMany(file => XDocument.Load(file).Root.Elements()).ToArray();
        }

        private static XElement RequireDef(IEnumerable<XElement> defs, XName type, string name)
        {
            var matches = defs.Where(def => def.Name == type && Value(def.Element("defName")) == name &&
                !string.Equals((string)def.Attribute("Abstract"), "true", StringComparison.OrdinalIgnoreCase)).ToArray();
            Assert.True(!string.IsNullOrEmpty(name) && matches.Length == 1,
                $"Expected one concrete {type} named '{name}', found {matches.Length}.");
            return matches[0];
        }

        private static string ThingClass(IEnumerable<XElement> defs, XElement def)
        {
            var parents = new HashSet<string>(StringComparer.Ordinal);
            var name = Value(def.Element("defName"));

            while (def.Element("thingClass") == null)
            {
                string parentName = (string)def.Attribute("ParentName");
                Assert.True(!string.IsNullOrWhiteSpace(parentName) && parents.Add(parentName),
                    $"Could not resolve thingClass for {name} at parent '{parentName}'.");
                var matches = defs.Where(candidate => candidate.Name == "ThingDef" &&
                    (string)candidate.Attribute("Name") == parentName).ToArray();
                Assert.True(matches.Length == 1,
                    $"Expected one ThingDef parent '{parentName}' for {name}, found {matches.Length}.");
                def = matches[0];
            }

            return Value(def.Element("thingClass"));
        }

        private static string Value(XElement element) => element?.Value.Trim();
    }
}
