// den0bot (c) StanR 2026 - MIT License
using System;
using Telegram.Bot.Types;

namespace den0bot.Events;

public class MessageEditEventArgs(Message? message) : EventArgs
{
	public Message? EditedMessage { get; } = message;
}
