// den0bot (c) StanR 2026 - MIT License

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace den0bot.DB.Types
{
	[Table("Girl")]
	public class Girl
	{
		[Key]
		public int Id { get; set; }

		public required string Link { get; set; }

		public required long ChatID { get; set; }

		public int Rating { get; set; }

		// seasonal ratings
		public int Season { get; set; }

		public int SeasonRating { get; set; }
	}
}
