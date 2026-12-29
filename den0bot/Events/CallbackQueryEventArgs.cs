// den0bot (c) StanR 2021 - MIT License
using System;
using Telegram.Bot.Types;

namespace den0bot.Events;

public class CallbackQueryEventArgs(CallbackQuery? callbackQuery) : EventArgs
{
	public CallbackQuery? CallbackQuery { get; } = callbackQuery;
}