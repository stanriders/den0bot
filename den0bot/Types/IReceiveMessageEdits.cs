// den0bot (c) StanR 2026 - MIT License

using System.Threading.Tasks;

namespace den0bot.Types
{
	interface IReceiveMessageEdits
	{
		Task ReceiveMessageEdit(Telegram.Bot.Types.Message? message);
	}
}
