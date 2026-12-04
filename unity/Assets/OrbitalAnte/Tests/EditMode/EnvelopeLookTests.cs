using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using OrbitalAnte.Audio;
using OrbitalAnte.Items;

namespace OrbitalAnte.Tests.EditMode
{
    /// <summary>The envelope's pictures and its screen: shapes that must fit together, and a show that stays sane at every moment.</summary>
    public sealed class EnvelopeLookTests
    {
        [Test]
        public void TheClosedFlap_CoversTheWholeOpening()
        {
            for (int x = 0; x < EnvelopeArt.Width; x++)
            {
                float edge = EnvelopeArt.PocketEdge(x + 0.5f);
                for (int y = 0; y + 1 < edge; y++)
                    Assert.Less(EnvelopeArt.FlapDistance(x + 0.5f, y + 0.5f), 0f, "the lining shows at " + x + "," + y + " with the flap shut");
            }
        }

        [Test]
        public void TheSeal_SitsOnTheFlap()
        {
            Assert.Less(EnvelopeArt.FlapDistance(EnvelopeArt.SealX, EnvelopeArt.SealY), 0f);
        }

        [Test]
        public void TheSealsHalves_MakeTheWholeSeal()
        {
            ArtImage whole = EnvelopeArt.Seal(0), left = EnvelopeArt.Seal(-1), right = EnvelopeArt.Seal(1);
            int c = EnvelopeArt.SealSize / 2;
            int checkedPixels = 0;
            for (int y = 10; y < EnvelopeArt.SealSize - 10; y += 3)
            for (int x = 10; x < EnvelopeArt.SealSize - 10; x += 3)
            {
                if (Math.Abs(x + 0.5f - EnvelopeArt.CrackX(y)) < 2f) continue;
                float w = whole.Alpha(x, y);
                if (w < 0.99f) continue;
                float l = left.Alpha(x, y), r = right.Alpha(x, y);
                Assert.AreEqual(1f, Math.Max(l, r), 0.02f, "a hole in the halves at " + x + "," + y);
                Assert.IsTrue(l < 0.02f || r < 0.02f, "both halves at " + x + "," + y);
                checkedPixels++;
            }
            Assert.Greater(checkedPixels, 500);
        }

        [Test]
        public void TheCard_FitsInsideTheEnvelope()
        {
            Assert.Less(EnvelopeArt.CardWidth, EnvelopeArt.Width);
            Assert.Less(EnvelopeArt.CardHeight, EnvelopeArt.Height);
            ArtImage card = EnvelopeArt.Card(ItemCatalog.CreateDefaults()[0], ItemRarity.Rare, null);
            Assert.AreEqual(EnvelopeArt.CardWidth, card.Width);
            Assert.AreEqual(1f, card.Alpha(EnvelopeArt.CardWidth / 2, EnvelopeArt.CardHeight / 2), 0.001f);
            Assert.AreEqual(0f, card.Alpha(0, 0), 0.001f, "the card's corners are rounded");
        }

        [Test]
        public void EveryPiece_HasPixelsInRange()
        {
            foreach (var piece in EnvelopeArt.Pieces())
            {
                ArtImage img = piece.Value();
                float sumA = 0f;
                foreach (float v in img.Pixels)
                {
                    Assert.IsFalse(float.IsNaN(v), piece.Key + " has a broken pixel");
                    Assert.That(v, Is.InRange(-0.0001f, 1.0001f), piece.Key);
                }
                for (int i = 3; i < img.Pixels.Length; i += 4) sumA += img.Pixels[i];
                Assert.Greater(sumA, 0f, piece.Key + " is empty");
            }
        }

        static EnvelopeShow Reveal(ItemRarity rarity) => new EnvelopeShow
        {
            mode = EnvelopeMode.Reveal, serial = 3, rarity = rarity, cardTexture = "Card", itemName = "Thing", kindLine = "Rare thing",
            blurb = "A line.", prompt = "Press A", effectName = rarity == ItemRarity.Celestial ? "Aurora" : "",
            effectColour = rarity == ItemRarity.Celestial ? new[] { 0.3f, 1f, 0.6f } : null,
        };

        [Test]
        public void TheRevealsMoments_ComeInOrder()
        {
            for (int r = 0; r < ItemLook.RarityCount; r++)
            {
                EnvelopeScene.Beats b = EnvelopeScene.BeatsFor((ItemRarity)r);
                float[] order = { b.starsStart, b.shakeStart, b.crackStart, b.splitStart, b.flapStart, b.flapEnd, b.riseEnd, b.moveEnd, b.textEnd };
                for (int i = 1; i < order.Length; i++) Assert.Greater(order[i], order[i - 1], (ItemRarity)r + " beat " + i);
                Assert.Less(b.Done, 10f, "the whole reveal stays under ten seconds");
            }
        }

        /// <summary>
        /// Constitution rule 9 (Ralph loop pass 16's design review): until the seal cracks, every prize's reveal is the same
        /// to see and to hear, so a long build-up never promises a rare prize and a Legendary never sounds like a Celestial
        /// stopped one rattle short. Only what lies hidden inside the closed envelope (the card) may differ.
        /// </summary>
        [Test]
        public void EveryPrize_BuildsUpTheSame_UntilTheSealCracks()
        {
            EnvelopeScene.Beats common = EnvelopeScene.BeatsFor(ItemRarity.Common);
            List<EnvelopeCue> commonCues = EnvelopeScene.Cues(Reveal(ItemRarity.Common));
            var seen = new List<DrawItem>();
            var other = new List<DrawItem>();
            int framesCompared = 0;
            for (int r = 1; r < ItemLook.RarityCount; r++)
            {
                var rarity = (ItemRarity)r;
                EnvelopeScene.Beats b = EnvelopeScene.BeatsFor(rarity);
                Assert.AreEqual(common.starsStart, b.starsStart, 1e-6, rarity + " lights its stars at another time");
                Assert.AreEqual(common.starStep, b.starStep, 1e-6, rarity + " steps its stars at another pace");
                Assert.AreEqual(common.shakeStart, b.shakeStart, 1e-6, rarity + " starts to strain at another time");
                Assert.AreEqual(common.crackStart, b.crackStart, 1e-6, rarity + " cracks at another time");

                for (float t = 0f; t < common.crackStart; t += 1f / 60f)
                {
                    EnvelopeScene.Frame(Reveal(ItemRarity.Common), t, seen);
                    EnvelopeScene.Frame(Reveal(rarity), t, other);
                    List<DrawItem> a = Shown(seen), c = Shown(other);
                    Assert.AreEqual(a.Count, c.Count, rarity + " draws something else at " + t);
                    for (int i = 0; i < a.Count; i++)
                    {
                        string at = rarity + " " + a[i].key + " at " + t;
                        Assert.AreEqual(a[i].key, c[i].key, at);
                        Assert.AreEqual(a[i].texture, c[i].texture, at);
                        Assert.AreEqual(a[i].text, c[i].text, at);
                        float[] x = { a[i].x, a[i].y, a[i].w, a[i].h, a[i].sx, a[i].sy, a[i].rotation, a[i].r, a[i].g, a[i].b, a[i].a };
                        float[] y = { c[i].x, c[i].y, c[i].w, c[i].h, c[i].sx, c[i].sy, c[i].rotation, c[i].r, c[i].g, c[i].b, c[i].a };
                        for (int k = 0; k < x.Length; k++) Assert.AreEqual(x[k], y[k], 1e-5f, at + " (value " + k + ")");
                    }
                    framesCompared++;
                }

                List<EnvelopeCue> cues = EnvelopeScene.Cues(Reveal(rarity));
                int before = 0;
                for (int i = 0; i < commonCues.Count && commonCues[i].time <= common.crackStart; i++)
                {
                    EnvelopeCue want = commonCues[i], got = cues[i];
                    string at = rarity + " cue " + i + " (" + want.eventId + ")";
                    Assert.AreEqual(want.eventId, got.eventId, at);
                    Assert.AreEqual(want.time, got.time, 1e-6f, at);
                    Assert.AreEqual(want.pitch, got.pitch, 1e-6f, at);
                    Assert.AreEqual(want.volume, got.volume, 1e-6f, at);
                    before++;
                }
                Assert.AreEqual(9 + 3 + 1, before, "nine stars, three rattles and the crack, the same for every prize");
                Assert.AreEqual("envelope.seal_crack", cues[before - 1].eventId);
            }
            Assert.Greater(framesCompared, 500);
        }

        /// <summary>What can be seen of a frame: everything but the card while it lies inside the closed envelope.</summary>
        static List<DrawItem> Shown(List<DrawItem> items)
        {
            var hidden = new HashSet<string> { "card" };
            var shown = new List<DrawItem>();
            foreach (DrawItem d in items)
            {
                if (hidden.Contains(d.key) || (!string.IsNullOrEmpty(d.parent) && hidden.Contains(d.parent)))
                {
                    hidden.Add(d.key);
                    continue;
                }
                shown.Add(d);
            }
            return shown;
        }

        [Test]
        public void EveryFrame_IsWellFormed()
        {
            var items = new List<DrawItem>();
            var shows = new List<EnvelopeShow> { new EnvelopeShow { mode = EnvelopeMode.RunStart, serial = 1, prompt = "Go" } };
            for (int r = 0; r < ItemLook.RarityCount; r++) shows.Add(Reveal((ItemRarity)r));
            foreach (EnvelopeShow show in shows)
            {
                for (float t = 0f; t < 12f; t += 1f / 30f)
                {
                    EnvelopeScene.Frame(show, t, items);
                    var keys = new HashSet<string>();
                    var groups = new HashSet<string>();
                    foreach (DrawItem d in items)
                    {
                        Assert.IsTrue(keys.Add(d.key), "two items called " + d.key + " at " + t);
                        foreach (float v in new[] { d.x, d.y, d.w, d.h, d.sx, d.sy, d.rotation, d.a })
                            Assert.IsFalse(float.IsNaN(v) || float.IsInfinity(v), d.key + " at " + t);
                        Assert.That(d.a, Is.InRange(0f, 1f), d.key);
                        if (!string.IsNullOrEmpty(d.parent)) Assert.IsTrue(groups.Contains(d.parent), d.key + " comes before its group");
                        if (d.kind == DrawKind.Group) groups.Add(d.key);
                        Assert.AreNotEqual("cardslot", d.key, "the card's place holder is always filled");
                    }
                }
            }
        }

        [Test]
        public void WhileInside_TheCardIsBetweenTheLiningAndThePocket()
        {
            EnvelopeShow show = Reveal(ItemRarity.Rare);
            EnvelopeScene.Beats b = EnvelopeScene.BeatsFor(ItemRarity.Rare);
            var items = new List<DrawItem>();
            EnvelopeScene.Frame(show, (b.riseStart + b.riseEnd) * 0.5f, items);
            int lining = items.FindIndex(i => i.key == "lining"), card = items.FindIndex(i => i.key == "card"), pocket = items.FindIndex(i => i.key == "pocket");
            Assert.That(lining, Is.LessThan(card));
            Assert.That(card, Is.LessThan(pocket));
        }

        [Test]
        public void TheResult_ShowsTheName_TheRarity_AndThePrompt()
        {
            EnvelopeShow show = Reveal(ItemRarity.Celestial);
            var items = new List<DrawItem>();
            EnvelopeScene.Frame(show, EnvelopeScene.BeatsFor(show.rarity).Done + 1f, items);
            Assert.IsTrue(items.Exists(i => i.key == "name" && i.text == "Thing"));
            Assert.IsTrue(items.Exists(i => i.key == "rarity" && i.text == "CELESTIAL"));
            Assert.IsTrue(items.Exists(i => i.key == "effect"));
            Assert.IsTrue(items.Exists(i => i.key == "prompt"));
            Assert.IsFalse(items.Exists(i => i.key == "pocket"), "the envelope has gone by the end");
        }

        [Test]
        public void TheRunStartScreen_PrintsTheRule_AndTheOdds()
        {
            var show = new EnvelopeShow { mode = EnvelopeMode.RunStart, serial = 1, oddsLine = EnvelopeScene.OddsLine(new PrizeOdds()), prompt = "Go" };
            var items = new List<DrawItem>();
            EnvelopeScene.Frame(show, 3f, items);
            Assert.IsTrue(items.Exists(i => i.key == "rule" && i.text.Contains("Ante 9")));
            DrawItem odds = items.Find(i => i.key == "odds");
            StringAssert.Contains("Celestial 0.5%", odds.text);
            StringAssert.Contains("Common 40%", odds.text);
        }

        [Test]
        public void EveryRevealCue_FallsWithinTheShow()
        {
            for (int r = 0; r < ItemLook.RarityCount; r++)
            {
                EnvelopeShow show = Reveal((ItemRarity)r);
                List<EnvelopeCue> cues = EnvelopeScene.Cues(show);
                for (int i = 1; i < cues.Count; i++) Assert.GreaterOrEqual(cues[i].time, cues[i - 1].time, "cues must be in time order");
                Assert.LessOrEqual(cues[cues.Count - 1].time, EnvelopeScene.BeatsFor(show.rarity).SkipTo, "the prize's sounds play before the skip point");
                // The prize's own two sounds come last (Ralph loop pass 16): the reveal, then its kind of thing.
                Assert.IsTrue(cues[cues.Count - 2].eventId.StartsWith("envelope.reveal."));
                Assert.IsTrue(cues[cues.Count - 1].eventId.StartsWith("envelope.kind."));
                for (int i = 0; i < cues.Count - 2; i++) Assert.IsFalse(EnvelopeScene.IsPrizeSound(cues[i].eventId), "only the prize's sounds play on a skip");
            }
        }

        // ------------------------------------------------------------------ Ralph loop pass 16's reviews

        static List<EnvelopeCue> CuesFor(ItemRarity rarity, ItemCategory kind)
        {
            EnvelopeShow show = Reveal(rarity);
            show.category = kind;
            return EnvelopeScene.Cues(show);
        }

        /// <summary>How many cues have played by <paramref name="now"/>: the screen plays every cue due before it reads a press.</summary>
        static int Played(List<EnvelopeCue> cues, float now)
        {
            int n = 0;
            while (n < cues.Count && cues[n].time <= now) n++;
            return n;
        }

        [Test]
        public void ASkipBeforeTheReveal_PlaysTheRevealAsTheResultShows_ItsKindTheSameGapAfter_AndDropsTheBuildUp()
        {
            int skips = 0;
            for (int r = 0; r < ItemLook.RarityCount; r++)
            {
                var rarity = (ItemRarity)r;
                EnvelopeScene.Beats b = EnvelopeScene.BeatsFor(rarity);
                foreach (float press in new[] { 0.7f, b.starsStart + 0.3f, b.shakeStart + 0.5f, b.crackStart + 0.1f, b.flapStart + 0.01f, b.burst - 0.01f })
                {
                    List<EnvelopeCue> cues = EnvelopeScene.Cues(Reveal(rarity));
                    int next = Played(cues, press);
                    EnvelopeScene.Skip(cues, next, press, b.SkipTo);
                    string at = rarity + " pressed at " + press;
                    Assert.AreEqual(next + 2, cues.Count, at + ": only the prize's two sounds are left to play");
                    Assert.AreEqual(EnvelopeScene.RevealSound(rarity), cues[next].eventId, at);
                    Assert.AreEqual(b.SkipTo, cues[next].time, 1e-5f, at + ": the reveal is heard as the result shows");
                    StringAssert.StartsWith("envelope.kind.", cues[next + 1].eventId, at);
                    Assert.AreEqual(b.SkipTo + EnvelopeScene.KindAfter, cues[next + 1].time, 1e-5f, at + ": its kind of thing keeps its gap");
                    skips++;
                }
            }
            Assert.AreEqual(6 * ItemLook.RarityCount, skips);
        }

        [Test]
        public void ASkipJustAfterTheReveal_KeepsTheWaitItsKindHadLeft_SoTheTwoAreNeverHeardTogether()
        {
            for (int r = 0; r < ItemLook.RarityCount; r++)
            {
                var rarity = (ItemRarity)r;
                EnvelopeScene.Beats b = EnvelopeScene.BeatsFor(rarity);
                foreach (float late in new[] { 0f, 0.05f, 0.2f })
                {
                    // The reveal played this very frame, or just before the press.
                    float press = b.burst + late;
                    List<EnvelopeCue> cues = EnvelopeScene.Cues(Reveal(rarity));
                    int next = Played(cues, press);
                    Assert.AreEqual(EnvelopeScene.RevealSound(rarity), cues[next - 1].eventId, "the reveal has played");
                    EnvelopeScene.Skip(cues, next, press, b.SkipTo);
                    Assert.AreEqual(next + 1, cues.Count, "only the kind is left");
                    float wait = cues[next].time - b.SkipTo;
                    Assert.Greater(wait, 0.05f, rarity + " " + late + ": never in the frame of the press");
                    Assert.AreEqual(EnvelopeScene.KindAfter, late + wait, 1e-5f, rarity + " " + late + ": heard as long after the reveal as without a skip");
                }
                // Pressed once both have played, there is nothing left to move.
                float after = b.burst + EnvelopeScene.KindAfter + 0.01f;
                List<EnvelopeCue> all = EnvelopeScene.Cues(Reveal(rarity));
                int done = Played(all, after);
                EnvelopeScene.Skip(all, done, after, b.SkipTo);
                Assert.AreEqual(done, all.Count);
            }
        }

        [Test]
        public void ACue_FallsBackOnlyWhenTheGameHasNoSoundOfItsOwn_NeverWhenItsOwnIsRefusedForAMoment()
        {
            var cue = new EnvelopeCue { eventId = "envelope.star", fallbackId = "reward.points.tick" };
            Assert.AreEqual("envelope.star", EnvelopeScene.SoundFor(cue, true));
            Assert.AreEqual("reward.points.tick", EnvelopeScene.SoundFor(cue, false));
            cue.fallbackId = "";
            Assert.AreEqual("envelope.star", EnvelopeScene.SoundFor(cue, true));
            Assert.IsNull(EnvelopeScene.SoundFor(cue, false), "no fallback, no sound");

            // The screen asks whether the game has the sound (AudioDirector.Has), never whether it played: a cue its
            // cooldown or voices refused stays silent.
            string screen = Runtime("Items", "EnvelopeScreen.cs");
            StringAssert.Contains("string id = EnvelopeScene.SoundFor(cue, audio.Has(cue.eventId));", screen);
            Assert.AreEqual(1, Count(screen, "PlayLocal("), "one place plays the envelope's sounds");
        }

        [Test]
        public void TheKindOfPrize_IsLiftedOverEachReveal_ByTheNumbersQaChecks()
        {
            string qa = RepoText("tools", "audio", "qa.py");
            Assert.IsNotNull(qa, "tools/audio/qa.py was not found from where the tests run");
            Match lift = Regex.Match(qa, @"kind_lift_db\s*=\s*\(([^)]*)\)");
            Assert.IsTrue(lift.Success, "qa.py keeps a copy of the lifts as kind_lift_db");
            string[] parts = lift.Groups[1].Value.Split(',');
            Assert.AreEqual(ItemLook.RarityCount, EnvelopeScene.KindLiftDb.Length, "one lift for each rarity");
            Assert.AreEqual(EnvelopeScene.KindLiftDb.Length, parts.Length, "qa.py's copy has as many");
            for (int i = 0; i < parts.Length; i++)
                Assert.AreEqual(EnvelopeScene.KindLiftDb[i], float.Parse(parts[i].Trim(), CultureInfo.InvariantCulture), 1e-6f, "lift " + (ItemRarity)i);
            Match after = Regex.Match(qa, @"kind_after,\s*kind_volume\s*=\s*([0-9.]+),\s*([0-9.]+)");
            Assert.IsTrue(after.Success, "qa.py keeps the kind's delay and volume");
            Assert.AreEqual(EnvelopeScene.KindAfter, float.Parse(after.Groups[1].Value, CultureInfo.InvariantCulture), 1e-6f);
            Assert.AreEqual(EnvelopeScene.KindBaseVolume, float.Parse(after.Groups[2].Value, CultureInfo.InvariantCulture), 1e-6f);

            Assert.AreEqual(EnvelopeScene.KindBaseVolume, EnvelopeScene.KindVolume(ItemRarity.Common), 1e-6f);
            for (int r = 1; r < ItemLook.RarityCount; r++)
                Assert.Greater(EnvelopeScene.KindVolume((ItemRarity)r), EnvelopeScene.KindVolume((ItemRarity)(r - 1)), "louder over a louder reveal");
            foreach (ItemCategory kind in Enum.GetValues(typeof(ItemCategory)))
                for (int r = 0; r < ItemLook.RarityCount; r++)
                {
                    List<EnvelopeCue> cues = CuesFor((ItemRarity)r, kind);
                    EnvelopeCue last = cues[cues.Count - 1];
                    Assert.AreEqual(EnvelopeScene.KindSound(kind), last.eventId);
                    Assert.AreEqual(EnvelopeScene.KindVolume((ItemRarity)r), last.volume, 1e-6f, kind + " over " + (ItemRarity)r);
                    Assert.AreEqual(cues[cues.Count - 2].time + EnvelopeScene.KindAfter, last.time, 1e-5f);
                }
        }

        [Test]
        public void ThePreview_StepsThroughEveryRarity_WithEveryKindAnEnvelopeCanGiveAtIt()
        {
            List<ItemSpec> catalog = ItemCatalog.CreateDefaults();
            List<EnvelopeScene.PreviewReveal> steps = EnvelopeScene.PreviewSteps(catalog);
            var pairs = new HashSet<string>();
            var rarities = new HashSet<ItemRarity>();
            ItemRarity last = ItemRarity.Common;
            foreach (EnvelopeScene.PreviewReveal step in steps)
            {
                Assert.IsNotNull(step.item);
                Assert.IsTrue(PrizeRoll.InEnvelopes(step.item), step.item.id + " never comes out of an envelope");
                Assert.GreaterOrEqual((int)step.rarity, (int)last, "the rarest last");
                last = step.rarity;
                if (step.rarity == ItemRarity.Celestial) Assert.IsTrue(step.item.CanCarryEffect, step.item.id + " cannot carry an effect");
                else Assert.AreEqual(step.rarity, step.item.rarity, step.item.id);
                Assert.IsTrue(pairs.Add(step.rarity + "/" + step.item.category), "one step for each rarity and kind");
                rarities.Add(step.rarity);
            }
            foreach (ItemSpec item in catalog)
            {
                if (!PrizeRoll.InEnvelopes(item)) continue;
                Assert.IsTrue(pairs.Contains(item.rarity + "/" + item.category), item.id + ": its rarity and kind are never previewed");
                if (item.CanCarryEffect) Assert.IsTrue(pairs.Contains(ItemRarity.Celestial + "/" + item.category), "a Celestial " + item.category + " is never previewed");
            }
            Assert.AreEqual(ItemLook.RarityCount, rarities.Count, "every rarity, Celestial too");
            Assert.AreEqual(0, EnvelopeScene.PreviewSteps(null).Count);
        }

        [Test]
        public void APreviewsReveal_NeverSaysThePrizeWasWon_AndThePreviewSavesNothing()
        {
            EnvelopeShow show = Reveal(ItemRarity.Exotic);
            show.fromTest = true;
            show.preview = true;
            var items = new List<DrawItem>();
            EnvelopeScene.Frame(show, EnvelopeScene.BeatsFor(show.rarity).Done + 1f, items);
            DrawItem owned = items.Find(i => i.key == "owned");
            Assert.AreEqual(EnvelopeScene.PreviewOwnedLine, owned.text);
            StringAssert.DoesNotContain("Added", owned.text);

            string director = Runtime("Items", "EnvelopeDirector.cs");
            string hear = Body(director, "public bool HearReveal(");
            StringAssert.Contains("EnvelopeScene.PreviewSteps(Catalog())", hear);
            StringAssert.Contains("fromTest = true", hear);
            StringAssert.Contains("show.preview = true;", hear);
            StringAssert.Contains("show.useLine = \"\";", hear);
            StringAssert.DoesNotContain("Save", hear);
            StringAssert.DoesNotContain("Book()", hear);
            StringAssert.Contains("if (!TestsAllowed", hear);

            // F6 on the Collection page, in editor and development builds only.
            string page = Runtime("UI", "CollectionPage.cs");
            // (The engine's namespace is not written out here: a test file that names it is left out of the cloud's run.)
            StringAssert.Contains("if (EnvelopeDirector.TestsAllowed && ", page);
            StringAssert.Contains(".InputSystem.Keyboard.current != null", page);
            StringAssert.Contains("f6Key.wasPressedThisFrame", page);
            StringAssert.Contains("EnvelopeDirector.Instance.HearReveal(_previewStep, () => SetVisible(true))", page);
        }

        [Test]
        public void OnlyThePrizesOwnSounds_WaitToBeLoaded_UntilAShowThatPlaysThemOpens()
        {
            for (int r = 0; r < ItemLook.RarityCount; r++)
                Assert.IsFalse(AudioManifest.WarmsAtStart(EnvelopeScene.RevealSound((ItemRarity)r)), (ItemRarity)r + "'s reveal");
            foreach (ItemCategory kind in Enum.GetValues(typeof(ItemCategory)))
                Assert.IsFalse(AudioManifest.WarmsAtStart(EnvelopeScene.KindSound(kind)), kind.ToString());
            foreach (string id in new[] { "envelope.present", "envelope.star", "envelope.rattle", "envelope.seal_crack", "envelope.seal_break",
                         "envelope.flap", "envelope.card_slide", "reward.target", "creature.ambusher.tunnel" })
                Assert.IsTrue(AudioManifest.WarmsAtStart(id), id + " is loaded at the start, as before");
            Assert.IsFalse(AudioManifest.WarmsAtStart(null));
            // Everything the manifest leaves out of the start is a prize sound, which the screen loads as its show opens:
            // the six reveals and the five kinds of prize.
            string json = RepoText("unity", "Assets", "OrbitalAnte", "Resources", "Audio", "audio_manifest.json");
            Assert.IsNotNull(json, "the audio manifest was not found from where the tests run");
            int left = 0;
            foreach (string id in AudioManifest.Parse(json).Events.Keys)
                if (!AudioManifest.WarmsAtStart(id))
                {
                    Assert.IsTrue(EnvelopeScene.IsPrizeSound(id), id + " is left out of the start but no show loads it");
                    left++;
                }
            Assert.AreEqual(ItemLook.RarityCount + 5, left);

            string screen = Runtime("Items", "EnvelopeScreen.cs"), director = Runtime("Audio", "AudioDirector.cs");
            StringAssert.Contains("if (EnvelopeScene.IsPrizeSound(_cues[i].eventId)) audio.Warm(_cues[i].eventId);", screen);
            Assert.Less(screen.IndexOf("audio.Warm(", StringComparison.Ordinal), screen.IndexOf("Apply();", screen.IndexOf("public void Show(", StringComparison.Ordinal), StringComparison.Ordinal),
                "warmed as the show opens, seconds before the reveal");
            StringAssert.Contains("if (!AudioManifest.WarmsAtStart(e.Id)) continue;", director);
            StringAssert.Contains("public void Warm(string eventId)", director);
        }

        [Test]
        public void TheScreensSkip_PassesWhereThePressCameFrom()
        {
            string screen = Runtime("Items", "EnvelopeScreen.cs");
            int from = screen.IndexOf("float from = _t;", StringComparison.Ordinal);
            int jump = screen.IndexOf("_t = b.SkipTo;", StringComparison.Ordinal);
            int skip = screen.IndexOf("EnvelopeScene.Skip(_cues, _nextCue, from, _t);", StringComparison.Ordinal);
            Assert.That(from, Is.GreaterThan(0));
            Assert.That(jump, Is.GreaterThan(from), "where the press came from is kept before the jump");
            Assert.That(skip, Is.GreaterThan(jump));
            Assert.That(screen.IndexOf("PlayCues();", skip, StringComparison.Ordinal), Is.GreaterThan(skip), "the reveal plays in the frame of the press");
        }

        static int Count(string text, string part)
        {
            int n = 0;
            for (int at = text.IndexOf(part, StringComparison.Ordinal); at >= 0; at = text.IndexOf(part, at + part.Length, StringComparison.Ordinal)) n++;
            return n;
        }

        /// <summary>A method's text, from its signature to the brace that closes it.</summary>
        static string Body(string text, string signature)
        {
            int start = text.IndexOf(signature, StringComparison.Ordinal);
            Assert.That(start, Is.GreaterThanOrEqualTo(0), signature + " not found");
            int open = text.IndexOf('{', start), depth = 0;
            for (int i = open; i < text.Length; i++)
            {
                if (text[i] == '{') depth++;
                else if (text[i] == '}' && --depth == 0) return text.Substring(start, i - start + 1);
            }
            return text.Substring(start);
        }

        static string Runtime(string folder, string file)
        {
            string dir = TestContext.CurrentContext.TestDirectory;
            for (int i = 0; i < 10 && dir != null; i++)
            {
                foreach (string candidate in new[] { Path.Combine(dir, "Assets", "OrbitalAnte", "Scripts", "Runtime"), Path.Combine(dir, "unity", "Assets", "OrbitalAnte", "Scripts", "Runtime") })
                    if (Directory.Exists(candidate)) return File.ReadAllText(Path.Combine(candidate, folder, file));
                dir = Path.GetDirectoryName(dir);
            }
            return File.ReadAllText(Path.Combine(Directory.GetCurrentDirectory(), "Assets", "OrbitalAnte", "Scripts", "Runtime", folder, file));
        }

        /// <summary>A file of the repository outside the Unity project (under tools), found from wherever the tests run; null if it is not there.</summary>
        static string RepoText(params string[] path)
        {
            string tail = Path.Combine(path);
            foreach (string start in new[] { TestContext.CurrentContext.TestDirectory, Directory.GetCurrentDirectory() })
            {
                string dir = start;
                for (int up = 0; up < 12 && !string.IsNullOrEmpty(dir); up++)
                {
                    string candidate = Path.Combine(dir, tail);
                    if (File.Exists(candidate)) return File.ReadAllText(candidate);
                    dir = Path.GetDirectoryName(dir);
                }
            }
            return null;
        }
    }
}
