using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using OrbitalAnte.Audio;
using OrbitalAnte.Items;
using OrbitalAnte.Melee;
using OrbitalAnte.UI;

namespace OrbitalAnte.Tests.EditMode
{
    /// <summary>
    /// Every sound the game asks for by name is a sound (Ralph loop pass 16). A name the manifest does not have plays
    /// nothing, and nothing says so: four creatures asked for "gore.pop.limb", which was never made, so the Blind
    /// stalker's legs and tail, the Drifting maw's fins and jaw and the Pack biter's fins and jaw came off in silence; and
    /// the envelope's thirteen sounds fell back to the discovery phrase, menu clicks or nothing. These tests read every
    /// name in the game's code, and every name the game builds from parts, and look each one up.
    /// </summary>
    public sealed class SoundCoverageTests
    {
        /// <summary>The first word of every sound's name: the families of the audio manifest, and the envelope's.</summary>
        static readonly string[] Families = { "amb", "ante", "creature", "enemy", "envelope", "fx", "gore", "hit", "impact", "melee", "player", "reward", "ship", "ui", "weapon" };

        /// <summary>A quoted name in a family, with what stands just before it and whether it is joined to more with a "+".</summary>
        static readonly Regex Quoted = new Regex("(StartsWith\\(\\s*)?\"((?:" + string.Join("|", Families) + ")(?:\\.[a-z0-9_]+)+\\.?)\"(\\s*\\+)?", RegexOptions.Compiled);

        /// <summary>
        /// Names put together in code from a start and a part. Each has its own test below, which builds every name it can
        /// make; a new one must be added here with its test, or <see cref="EveryNameTheCodeBuilds_HasATestThatBuildsItsNames"/>
        /// fails.
        /// </summary>
        static readonly string[] BuiltFrom = { "reward.tier", "gore.pop." };

        [Test]
        public void EverySoundTheGameNames_IsInTheManifest()
        {
            AudioManifest manifest = Manifest();
            var missing = new List<string>();
            int seen = 0;
            foreach (Named n in NamesInCode())
            {
                if (n.Prefix || n.Joined || n.Stream) continue;
                seen++;
                if (!manifest.Events.ContainsKey(n.Id)) missing.Add(n.Id + " (" + n.Where + ")");
            }
            Assert.Greater(seen, 100, "the code's sound names were not found");
            Assert.IsEmpty(missing, "the game asks for sounds that were never made, so they play nothing:\n" + string.Join("\n", missing));
        }

        [Test]
        public void EveryNameTheCodeBuilds_HasATestThatBuildsItsNames()
        {
            var unknown = new List<string>();
            foreach (Named n in NamesInCode())
                if (n.Joined && !n.Prefix && !n.Stream && Array.IndexOf(BuiltFrom, n.Id) < 0) unknown.Add(n.Id + " (" + n.Where + ")");
            Assert.IsEmpty(unknown, "a sound's name is built from parts here with no test that builds every name it can make:\n" + string.Join("\n", unknown));
        }

        [Test]
        public void TheGunLaddersFanfares_AreTheFourRewardTiers()
        {
            // GunLadderFx plays "reward.tier" + its rung, held to 1 to 4.
            StringAssert.Contains("int tier = Mathf.Clamp(Ladder.Rung, 1, 4);", Read("Combat", "GunLadderFx.cs"));
            AudioManifest manifest = Manifest();
            for (int tier = 1; tier <= 4; tier++) Assert.IsTrue(manifest.Events.ContainsKey("reward.tier" + tier), "reward.tier" + tier);
        }

        [Test]
        public void TheShowcasesPops_AreAllMade()
        {
            // The audio showcase (DemoTimeline) plays "gore.pop." + a size.
            AudioManifest manifest = Manifest();
            MatchCollection sizes = Regex.Matches(Read("Audio", "DemoTimeline.cs"), "Pop\\([^,]+,\\s*\"([a-z]+)\"");
            Assert.Greater(sizes.Count, 3);
            foreach (Match m in sizes) Assert.IsTrue(manifest.Events.ContainsKey("gore.pop." + m.Groups[1].Value), "gore.pop." + m.Groups[1].Value);
        }

        [Test]
        public void EveryEnvelopeSound_IsMade_ForEveryRarityAndKindOfPrize()
        {
            AudioManifest manifest = Manifest();
            var asked = new HashSet<string>();
            foreach (EnvelopeCue cue in EnvelopeScene.Cues(new EnvelopeShow { mode = EnvelopeMode.RunStart, serial = 1 })) Add(asked, cue);
            foreach (ItemRarity rarity in Enum.GetValues(typeof(ItemRarity)))
                foreach (ItemCategory category in Enum.GetValues(typeof(ItemCategory)))
                    foreach (EnvelopeCue cue in EnvelopeScene.Cues(new EnvelopeShow { mode = EnvelopeMode.Reveal, serial = 2, rarity = rarity, category = category }))
                        Add(asked, cue);
            Assert.GreaterOrEqual(asked.Count, 7 + 6 + 5, "the envelope's own sounds");
            foreach (string id in asked) Assert.IsTrue(manifest.Events.ContainsKey(id), id + " is asked for by the envelope and was never made");
        }

        static void Add(HashSet<string> into, EnvelopeCue cue)
        {
            into.Add(cue.eventId);
            if (!string.IsNullOrEmpty(cue.fallbackId)) into.Add(cue.fallbackId);
        }

        [Test]
        public void EveryMeleeSound_IsMade_ForEveryWeaponThatCanAskForIt()
        {
            AudioManifest manifest = Manifest();
            var asked = new List<string>();
            foreach (string id in MeleeCatalog.Ids)
            {
                foreach (string what in new[] { "swing", "hit", "sweet" }) asked.Add(MeleeRules.SoundEvent(id, what));
                // Only an item that overheats can lock, come ready again or overheat (PlayerMelee).
                if (MeleeCatalog.Defaults(id).HeatSwings > 0)
                    foreach (string what in new[] { "locked", "ready", "overheat" }) asked.Add(MeleeRules.SoundEvent(id, what));
            }
            asked.Add(MeleeRules.SoundEvent(MeleeCatalog.LaserSwordId, "hum"));
            asked.Add(MeleeRules.SoundEvent(MeleeCatalog.FryingPanId, "clang"));
            asked.Add(MeleeRules.SoundEvent(MeleeCatalog.ButterflyKnifeId, "takedown"));
            // Every way PlayerMelee builds a melee sound's name is one of these.
            MatchCollection built = Regex.Matches(Read("Melee", "PlayerMelee.cs"), "SoundEvent\\([^,]+,\\s*\"([a-z]+)\"\\)");
            Assert.Greater(built.Count, 5);
            foreach (Match m in built)
                Assert.IsTrue(asked.Exists(a => a.EndsWith("." + m.Groups[1].Value, StringComparison.Ordinal)), "PlayerMelee asks for a melee \"" + m.Groups[1].Value + "\" this test does not build");
            foreach (string id in asked) Assert.IsTrue(manifest.Events.ContainsKey(id), id);
        }

        [Test]
        public void EveryHitsDing_IsMade()
        {
            AudioManifest manifest = Manifest();
            foreach (HitKind kind in Enum.GetValues(typeof(HitKind)))
            {
                string ding = HitConfirm.Ding(kind);
                if (ding != null) Assert.IsTrue(manifest.Events.ContainsKey(ding), kind + ": " + ding);
            }
        }

        [Test]
        public void ACreaturesPiece_PopsLikeAPersonsPieceOfItsSize()
        {
            // The creatures that asked for "gore.pop.limb" now ask for a person's pop of the piece's size: a fish's fin or
            // a gill as a hand's, a leg or a fish's jaw as a forearm's, a shark's fin, tail or jaw or a tail's length as a thigh's.
            foreach (string kind in new[] { "Stalker", "Maw", "Biter", "Ambusher" })
            {
                string code = Read("Creatures", kind + ".cs");
                StringAssert.DoesNotContain("gore.pop.limb", code, kind);
                foreach (Match m in Regex.Matches(code, "\"(gore\\.pop\\.[a-z]+)\""))
                    StringAssert.IsMatch("^gore\\.pop\\.(small|medium|big|torso|head)$", m.Groups[1].Value, kind);
            }
        }

        // ------------------------------------------------------------------ reading the code

        struct Named
        {
            public string Id, Where;
            /// <summary>Asked about with StartsWith: a start, not a name.</summary>
            public bool Prefix;
            /// <summary>Joined to more with a "+": the start of a built name.</summary>
            public bool Joined;
            /// <summary>The name of a stream of seeded numbers (GameSession.Stream), not a sound.</summary>
            public bool Stream;
        }

        static IEnumerable<Named> NamesInCode()
        {
            string scripts = Path.GetDirectoryName(RuntimeFolder());
            foreach (string folder in new[] { "Runtime", "Editor" })
            {
                string root = Path.Combine(scripts, folder);
                if (!Directory.Exists(root)) continue;
                foreach (string file in Directory.GetFiles(root, "*.cs", SearchOption.AllDirectories))
                {
                    string[] lines = File.ReadAllLines(file);
                    for (int i = 0; i < lines.Length; i++)
                    {
                        string line = lines[i];
                        string trimmed = line.TrimStart();
                        if (trimmed.StartsWith("//", StringComparison.Ordinal) || trimmed.StartsWith("///", StringComparison.Ordinal)) continue;
                        foreach (Match m in Quoted.Matches(line))
                        {
                            string id = m.Groups[2].Value;
                            yield return new Named
                            {
                                Id = id,
                                Where = Path.GetFileName(file) + ":" + (i + 1),
                                Prefix = m.Groups[1].Success,
                                Joined = m.Groups[3].Success || id.EndsWith(".", StringComparison.Ordinal),
                                Stream = line.Contains("Stream"),
                            };
                        }
                    }
                }
            }
        }

        static AudioManifest Manifest()
        {
            string folder = AudioFolder();
            if (folder == null) Assert.Ignore("The audio folder was not found from here.");
            return AudioManifest.Parse(File.ReadAllText(Path.Combine(folder, "audio_manifest.json")));
        }

        static string AudioFolder()
        {
            string dir = TestContext.CurrentContext.TestDirectory;
            for (int i = 0; i < 10 && dir != null; i++)
            {
                foreach (string rel in new[] { Path.Combine("Assets", "OrbitalAnte", "Resources", "Audio"), Path.Combine("unity", "Assets", "OrbitalAnte", "Resources", "Audio") })
                {
                    string p = Path.Combine(dir, rel);
                    if (Directory.Exists(p)) return p;
                }
                dir = Path.GetDirectoryName(dir);
            }
            return null;
        }

        static string Read(string folder, string file) => File.ReadAllText(Path.Combine(RuntimeFolder(), folder, file));

        static string RuntimeFolder()
        {
            string dir = TestContext.CurrentContext.TestDirectory;
            for (int i = 0; i < 10 && dir != null; i++)
            {
                foreach (string candidate in new[] { Path.Combine(dir, "Assets", "OrbitalAnte", "Scripts", "Runtime"), Path.Combine(dir, "unity", "Assets", "OrbitalAnte", "Scripts", "Runtime") })
                    if (Directory.Exists(candidate)) return candidate;
                dir = Path.GetDirectoryName(dir);
            }
            return Path.Combine(Directory.GetCurrentDirectory(), "Assets", "OrbitalAnte", "Scripts", "Runtime");
        }
    }
}
