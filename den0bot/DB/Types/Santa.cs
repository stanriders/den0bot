// den0bot (c) StanR 2026 - MIT License

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace den0bot.DB.Types
{
	[Table("Santa")]
	public class Santa
	{
		[Key]
		public required string Sender { get; set; }

		public required string Receiver { get; set; }
	}
}
