// den0bot (c) StanR 2026 - MIT License
using System;
using Telegram.Bot.Types;

namespace den0bot.Events;

public class MessageEventArgs(Message? message) : EventArgs
{
	public Message? Message { get; } = message;
}