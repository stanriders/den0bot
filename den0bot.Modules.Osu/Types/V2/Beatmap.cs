// den0bot (c) StanR 2026 - MIT License
using System;
using System.Collections.Generic;
using System.Linq;
using den0bot.Util;
using osu.Game.Online.API;
using osu.Game.Online.API.Requests.Responses;
using osu.Game.Rulesets.Mods;
using osu.Game.Utils;
using Serilog;

namespace den0bot.Modules.Osu.Types.V2
{
	public class Beatmap : APIBeatmap
	{
		public string GetFormattedMapInfo(bool includeName = false)
		{
			return GetFormattedMapInfo([], includeName);
		}

		public string GetFormattedMapInfo(Mod[] mods, bool includeName = false)
		{
			var ruleset = PpCalculation.GetRuleset(RulesetID);

			// mods from links aren't guaranteed to be using correct ruleset
			mods = mods.Select(x => ruleset.CreateModFromAcronym(x.Acronym)).OfType<Mod>().ToArray();

			string pp = string.Empty;
			osu.Game.Rulesets.Difficulty.DifficultyAttributes? attributes = null;

			try
			{
				attributes = PpCalculation.CalculateDifficulty(mods, this);
				if (attributes != null)
				{
					double info100 = PpCalculation.CalculatePerformance(100, mods, attributes, this) ?? 0;
					if (info100 > 0)
					{
						pp = $"100% - {info100:N2}pp";

						double info98 = PpCalculation.CalculatePerformance(98, mods, attributes, this) ?? 0;
						if (info98 > 0)
							pp += $" | 98% - {info98:N2}pp";

						double info95 = PpCalculation.CalculatePerformance(95, mods, attributes, this) ?? 0;
						if (info95 > 0)
							pp += $" | 95% - {info95:N2}pp";
					}
				}
			}
			catch (Exception e)
			{
				Log.Error($"PP failed: {e.InnerMessageIfAny()}");
			}

			var fullName = string.Empty;
			if (includeName)
			{
				fullName = $"<a href=\"{Link}\">{BeatmapSet?.Artist} - {BeatmapSet?.Title}</a>\n";
			}

			var apiMods = mods.Select(x => new APIMod(x)).ToArray();
			var difficulty = ruleset.GetAdjustedDisplayDifficulty(this, mods);

			switch (Ruleset.ShortName)
			{
				case "osu":
					return
						$"{fullName}" +
						$"[{DifficultyName.FilterToHTML()}] - {attributes?.StarRating:N2}* - {ModdedDrainLength(apiMods):mm\':\'ss} - {BeatmapSet?.AuthorString} - <b>{Status}</b>\n" +
						$"⭕️ | <b>CS:</b> {difficulty.CircleSize:N2} | <b>AR:</b> {difficulty.ApproachRate:N2} | <b>OD:</b> {difficulty.OverallDifficulty:N2} | <b>BPM:</b> {ModdedBPM(mods):N2}\n" +
						$"{pp}";
				case "taiko":
					return
						$"{fullName}" +
						$"[{DifficultyName.FilterToHTML()}] - {attributes?.StarRating:N2}* - {ModdedDrainLength(apiMods):mm\':\'ss} - {BeatmapSet?.AuthorString} - <b>{Status}</b>\n" +
						$"🥁 | <b>OD:</b> {difficulty.OverallDifficulty:N2} | <b>BPM:</b> {ModdedBPM(mods):N2}\n" +
						$"{pp}";
				case "fruits":
					return
						$"{fullName}" +
						$"[{DifficultyName.FilterToHTML()}] - {attributes?.StarRating:N2}* - {ModdedDrainLength(apiMods):mm\':\'ss} - {BeatmapSet?.AuthorString} - <b>{Status}</b>\n" +
						$"🍎 | <b>CS:</b> {difficulty.CircleSize:N2} | <b>AR:</b> {difficulty.ApproachRate:N2} | <b>OD:</b> {difficulty.OverallDifficulty:N2} | <b>BPM:</b> {ModdedBPM(mods):N2}\n" +
						$"{pp}";
				case "mania":
					return
						$"{fullName}" +
						$"[{DifficultyName.FilterToHTML()}] - {attributes?.StarRating:N2}* - {ModdedDrainLength(apiMods):mm\':\'ss} - {BeatmapSet?.AuthorString} - <b>{Status}</b>\n" +
						$"🎹 | <b>Keys:</b> {CircleSize:N0} | <b>OD:</b> {difficulty.OverallDifficulty:N2} | <b>BPM:</b> {ModdedBPM(mods):N2}\n" +
						$"{pp}";
				default:
					return string.Empty;
			}
		}

		public string Link => "https://osu.ppy.sh/beatmaps/" + OnlineID;

		private byte[]? fileBytes = null;
		public byte[]? FileBytes
		{
			get
			{
				try
				{
					if (fileBytes == null)
					{
						fileBytes = Web.DownloadBytes("https://osu.ppy.sh/osu/" + OnlineID).Result;
					}
					return fileBytes;
				}
				catch (Exception e)
				{
					Log.Error($"File - {e.InnerMessageIfAny()}");
					return null;
				}
			}
		}

		private double ModdedBPM(IEnumerable<Mod> mods)
		{
			return BPM * ModUtils.CalculateRateWithMods(mods);
		}

		private TimeSpan ModdedDrainLength(IEnumerable<Mod> mods)
		{
			return TimeSpan.FromMilliseconds(Length / ModUtils.CalculateRateWithMods(mods));
		}
	}
}
