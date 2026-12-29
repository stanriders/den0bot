// den0bot (c) StanR 2026 - MIT License

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace den0bot.DB.Types
{
	[Table("User")]
	public class User
	{
		[Key]
		public required long TelegramID { get; set; }
		public required string Username { get; set; }
	}
}
