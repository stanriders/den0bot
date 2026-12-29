// den0bot (c) StanR 2024 - MIT License

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using den0bot.Events;
using den0bot.Util;
using Serilog;
using Serilog.Context;
using Telegram.Bot;
using Telegram.Bot.Exceptions;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Types.ReplyMarkups;
using CallbackQueryEventArgs = den0bot.Events.CallbackQueryEventArgs;
using MessageEventArgs = den0bot.Events.MessageEventArgs;
using User = Telegram.Bot.Types.User;

namespace den0bot
{
	public static class API
	{
		public static User? BotUser { get; private set; }
		private static TelegramBotClient api = null!;

		/// <summary>
		/// Connect and start receiving messages. Returns false if failed to connect.
		/// </summary>
		public static bool Connect(string token)
		{
			if (string.IsNullOrEmpty(token))
			{
				Log.Error("Telegram token is null or empty!");
				return false;
			}

			Log.Information("Connecting...");
			api = new TelegramBotClient(token);
			if (!api.TestApi().Result)
			{
				Log.Error("API Test failed, shutting down!");
				return false;
			}

			BotUser = api.GetMe().Result;

			Log.Information("API Test successful, starting receiving...");
			api.StartReceiving(new DefaultUpdateHandler(HandleUpdates, HandleError));

			Log.Information("Connected!");
			return true;
		}

		public static event EventHandler<MessageEventArgs>? OnMessage;
		public static event EventHandler<MessageEditEventArgs>? OnMessageEdit;
		public static event EventHandler<CallbackQueryEventArgs>? OnCallback;

		private static Task HandleUpdates(ITelegramBotClient botClient, Update update,
			CancellationToken cancellationToken)
		{
			switch (update.Type)
			{
				case UpdateType.Message:
					OnMessage?.Invoke(api, new MessageEventArgs(update.Message));
					break;
				case UpdateType.EditedMessage:
					OnMessageEdit?.Invoke(api, new MessageEditEventArgs(update.EditedMessage));
					break;
				case UpdateType.CallbackQuery:
					OnCallback?.Invoke(api, new CallbackQueryEventArgs(update.CallbackQuery));
					break;
			}

			return Task.CompletedTask;
		}

		private static Task HandleError(ITelegramBotClient botClient, Exception exception,
			CancellationToken cancellationToken)
		{
			Log.Error(exception, exception.InnerMessageIfAny());

			return Task.CompletedTask;
		}

		/// <summary>
		/// Send message
		/// </summary>
		/// <param name="message">Text to send</param>
		/// <param name="chatId">Chat ID to send message to</param>
		/// <param name="parseMode">ParseMode to use (None/Markdown/HTML)</param>
		/// <param name="replyToId">Message ID to reply to</param>
		/// <param name="replyMarkup"></param>
		/// <param name="disablePreview"></param>
		public static async Task<Message?> SendMessage(string message, long chatId, ParseMode parseMode = ParseMode.None,
			int replyToId = 0, ReplyMarkup? replyMarkup = null, bool disablePreview = true)
		{
			using var _ = LogContext.PushProperty("OutData", new
			{
				ChatID = chatId,
				Message = message,
				ParseMode = parseMode,
				ReplyID = replyToId,
				ReplyMarkup = replyMarkup,
				DisablePreview = disablePreview
			});
			try
			{
				if (!string.IsNullOrEmpty(message))
				{
					return await api.SendMessage(chatId, message, parseMode, replyToId != 0 ? new ReplyParameters { MessageId = replyToId } : null, replyMarkup, 
						new LinkPreviewOptions { IsDisabled = disablePreview });
				}
			}
			catch (Exception ex)
			{
				Log.Error(ex, ex.InnerMessageIfAny());
			}

			return null;
		}

		/// <summary>
		/// Send photo
		/// </summary>
		/// <param name="photo">Photo to send. Can be both internal telegram photo ID or a link</param>
		/// <param name="chatId">Chat ID to send photo to</param>
		/// <param name="caption">Photo caption if any</param>
		/// <param name="parseMode">ParseMode</param>
		/// <param name="replyToId">Message to reply to</param>
		/// <param name="replyMarkup"></param>
		/// <param name="sendTextIfFailed"></param>
		public static async Task<Message?> SendPhoto(string? photo, long chatId, string caption = "",
			ParseMode parseMode = ParseMode.None, int replyToId = 0, ReplyMarkup? replyMarkup = null,
			bool sendTextIfFailed = true)
		{
			using var _ = LogContext.PushProperty("OutData", new
			{
				Photo = photo,
				ChatID = chatId,
				Message = caption,
				ParseMode = parseMode,
				ReplyID = replyToId,
				ReplyMarkup = replyMarkup,
				SendTextIfFailed = sendTextIfFailed
			});

			try
			{
				if (!string.IsNullOrEmpty(photo))
				{
					return await api.SendPhoto(chatId, new InputFileId(photo), caption, parseMode,
						replyParameters: replyToId != 0 ? new ReplyParameters { MessageId = replyToId } : null,
						replyMarkup: replyMarkup);
				}
			}
			catch (ApiRequestException ex)
			{
				Log.Error(ex, ex.InnerMessageIfAny());
				if (sendTextIfFailed)
				{
					return await api.SendMessage(chatId, caption, parseMode, 
						replyParameters: replyToId != 0 ? new ReplyParameters { MessageId = replyToId } : null,
						replyMarkup: replyMarkup);
				}
			}
			catch (Exception ex)
			{
				Log.Error(ex, ex.InnerMessageIfAny());
			}

			return null;
		}

		/// <summary>
		/// Send multiple photos in an album
		/// </summary>
		/// <param name="photos">Array of InputMediaPhoto photos</param>
		/// <param name="chatId">Chat to send photos to</param>
		public static async Task<Message[]?> SendMultiplePhotos(List<InputMediaPhoto> photos, long chatId)
		{
			using var _ = LogContext.PushProperty("OutData", new
			{
				Photos = photos,
				ChatID = chatId
			});

			try
			{
				if (photos != null && photos.Count > 1)
				{
					return await api.SendMediaGroup(chatId, photos);
				}
			}
			catch (Exception ex)
			{
				Log.Error(ex, ex.InnerMessageIfAny());
			}

			return null;
		}

		/// <summary>
		/// Send sticker
		/// </summary>
		/// <param name="sticker">Telegram sticker ID</param>
		/// <param name="chatId">Chat to send sticker to</param>
		/// <param name="replyToId">Message to reply to</param>
		public static async Task<Message?> SendSticker(InputFileId sticker, long chatId, int? replyToId = null)
		{
			using var _ = LogContext.PushProperty("OutData", new
			{
				Sticker = sticker,
				ChatID = chatId,
				ReplyTo = replyToId
			});

			try
			{
				return await api.SendSticker(chatId, sticker, replyParameters: replyToId != null ? new ReplyParameters { MessageId = replyToId.Value } : null);
			}
			catch (Exception ex)
			{
				Log.Error(ex, ex.InnerMessageIfAny());
			}

			return null;
		}

		/// <summary>
		/// Returns array of chat members that are admins
		/// </summary>
		public static async Task<ChatMember[]?> GetAdmins(long chatId)
		{
			using var _ = LogContext.PushProperty("ChatID", chatId);

			try
			{
				return await api.GetChatAdministrators(chatId);
			}
			catch (Exception ex)
			{
				Log.Error(ex, ex.InnerMessageIfAny());
			}

			return null;
		}

		/// <summary>
		/// Remove message from a chat if bot have enough rights
		/// </summary>
		/// <param name="chatId">Chat ID to remove message from</param>
		/// <param name="msgId">Message to remove</param>
		public static async Task RemoveMessage(long chatId, int msgId)
		{
			using var _ = LogContext.PushProperty("OutData", new
			{
				ChatID = chatId,
				MessageID = msgId
			});

			try
			{
				await api.DeleteMessage(chatId, msgId);
			}
			catch (Exception ex)
			{
				Log.Error(ex, ex.InnerMessageIfAny());
			}
		}

		/// <summary>
		/// Edit message
		/// </summary>
		/// <param name="chatId">Chat ID to edit message in</param>
		/// <param name="messageId">Message to edit</param>
		/// <param name="message">New message</param>
		/// <param name="replyMarkup"></param>
		/// <param name="parseMode"></param>
		/// <param name="disablePreview"></param>
		public static async Task<Message?> EditMessage(long chatId, int messageId, string message,
			InlineKeyboardMarkup? replyMarkup = null, ParseMode parseMode = ParseMode.None, bool disablePreview = true)
		{
			using var _ = LogContext.PushProperty("OutData", new
			{
				MessageID = messageId,
				ChatID = chatId,
				Message = message,
				ParseMode = parseMode,
				ReplyMarkup = replyMarkup
			});

			try
			{
				return await api.EditMessageText(chatId, messageId, message, parseMode,
					linkPreviewOptions: new LinkPreviewOptions { IsDisabled = disablePreview },
					replyMarkup: replyMarkup);
			}
			catch (Exception ex)
			{
				Log.Error(ex, ex.InnerMessageIfAny());
			}

			return null;
		}

		/// <summary>
		/// Edit media caption
		/// </summary>
		/// <param name="chatId">Chat ID to edit message in</param>
		/// <param name="messageId">Message to edit</param>
		/// <param name="caption">New caption</param>
		/// <param name="replyMarkup"></param>
		/// <param name="parseMode"></param>
		public static async Task<Message?> EditMediaCaption(long chatId, int messageId, string? caption,
			InlineKeyboardMarkup? replyMarkup = null, ParseMode parseMode = ParseMode.None)
		{
			using var _ = LogContext.PushProperty("OutData", new
			{
				MessageID = messageId,
				ChatID = chatId,
				Message = caption,
				ParseMode = parseMode,
				ReplyMarkup = replyMarkup
			});

			try
			{
				return await api.EditMessageCaption(chatId, messageId, caption,
					replyMarkup: replyMarkup,
					parseMode: parseMode);
			}
			catch (Exception ex)
			{
				Log.Error(ex, ex.InnerMessageIfAny());
			}

			return null;
		}

		/// <summary>
		/// Answer callback query after receiving it
		/// </summary>
		/// <param name="callbackId">Callback ID that we need to answer</param>
		/// <param name="text">Text to send</param>
		/// <param name="showAlert">Alert user</param>
		public static async Task AnswerCallbackQuery(string callbackId, string? text = null, bool showAlert = false)
		{
			using var _ = LogContext.PushProperty("OutData", new
			{
				CallbackID = callbackId,
				Message = text,
				ShowAlert = showAlert
			});

			try
			{
				await api.AnswerCallbackQuery(callbackId, text, showAlert);
			}
			catch (Exception ex)
			{
				Log.Error(ex, ex.InnerMessageIfAny());
			}
		}

		/// <summary>
		/// Send voice message (or just audio file if it's not vorbis ogg)
		/// </summary>
		/// <param name="audio">Audio to send</param>
		/// <param name="chatId">Chat ID to send photo to</param>
		/// <param name="caption"></param>
		/// <param name="parseMode"></param>
		/// <param name="replyToId"></param>
		/// <param name="duration"></param>
		public static async Task<Message?> SendVoice(InputFile audio, long chatId, string? caption = null,
			ParseMode parseMode = ParseMode.None, int replyToId = 0, int duration = 0)
		{
			using var _ = LogContext.PushProperty("OutData", new
			{
				Audio = audio,
				Duration = duration,
				ChatID = chatId,
				Message = caption,
				ParseMode = parseMode,
				ReplyID = replyToId
			});

			try
			{
				return await api.SendVoice(chatId, audio, caption, parseMode,
					duration: duration,
					replyParameters: replyToId != 0 ? new ReplyParameters { MessageId = replyToId } : null);
			}
			catch (Exception ex)
			{
				Log.Error(ex, ex.InnerMessageIfAny());
			}

			return null;
		}

		/// <summary>
		/// Updates admin rights on a user 
		/// </summary>
		public static async Task<bool> UpdateAdmin(long chatId, long userId,
			bool isAnonymous = false,
			bool canManageChat = false,
			bool canChangeInfo = false,
			bool canPostMessages = false,
			bool canEditMessages = false,
			bool canDeleteMessages = false,
			bool canManageVoiceChats = false,
			bool canInviteUsers = false,
			bool canRestrictMembers = false,
			bool canPinMessages = false,
			bool canPromoteMembers = false)
		{
			using var _ = LogContext.PushProperty("OutData", new
			{
				ChatID = chatId,
				UserId = userId,
			});

			try
			{
				await api.PromoteChatMember(chatId, userId, isAnonymous, canManageChat, canChangeInfo,
					canPostMessages, canEditMessages,
					canDeleteMessages, canManageVoiceChats, canInviteUsers, canRestrictMembers, canPinMessages,
					canPromoteMembers);
				return true;
			}
			catch (Exception e)
			{
				Log.Error(e, e.ToString());
				return false;
			}
		}

		/// <summary>
		/// Updates user permissions
		/// </summary>
		public static async Task<bool> UpdatePermissions(long chatId, long userId, ChatPermissions permissions)
		{
			using var _ = LogContext.PushProperty("OutData", new
			{
				ChatID = chatId,
				UserId = userId,
			});

			try
			{
				await api.RestrictChatMember(chatId, userId, permissions);
				return true;
			}
			catch (Exception e)
			{
				Log.Error(e, e.ToString());
				return false;
			}
		}

		/// <summary>
		/// Removes user from ban list if they're in and kicks if they're not
		/// </summary>
		public static async Task<bool> UnbanUser(long chatId, long userId)
		{
			using var _ = LogContext.PushProperty("OutData", new
			{
				ChatID = chatId,
				UserId = userId,
			});

			try
			{
				await api.UnbanChatMember(chatId, userId);
				return true;
			}
			catch (Exception e)
			{
				Log.Error(e, e.ToString());
				return false;
			}
		}

		/// <summary>
		/// Downloads file from the server using File ID
		/// </summary>
		/// <param name="fileId">File ID to download</param>
		/// <param name="path">Where to download</param>
		public static async Task<bool> DownloadFile(string fileId, string path)
		{
			if (string.IsNullOrEmpty(fileId) || string.IsNullOrEmpty(path))
				return false;

			using var _ = LogContext.PushProperty("OutData", new
			{
				FileId = fileId,
				Path = path
			});

			try
			{
				await using var stream = new MemoryStream();

				var file = await api.GetFile(fileId);
				await api.DownloadFile(file.FilePath, stream);

				await System.IO.File.WriteAllBytesAsync(path, stream.ToArray());
			}
			catch (Exception e)
			{
				Log.Error(e, e.InnerMessageIfAny());
				return false;
			}

			return true;
		}

		public static async Task<bool> SendVideo(Stream video, long chatId, string caption = "", int replyToId = 0)
		{
			using var _ = LogContext.PushProperty("OutData", new
			{
				Video = video,
				ChatID = chatId,
				Message = caption,
				ReplyID = replyToId
			});

			try
			{
				await api.SendVideo(chatId, InputFile.FromStream(video), 
						caption: caption, replyParameters: replyToId != 0 ? new ReplyParameters { MessageId = replyToId } : null);

				return true;
			}
			catch (Exception ex)
			{
				Log.Error(ex, ex.InnerMessageIfAny());
				return false;
			}
		}

		public static async Task<bool> SendVideo(string video, long chatId, string caption = "", int replyToId = 0)
		{
			using var _ = LogContext.PushProperty("OutData", new
			{
				Video = video,
				ChatID = chatId,
				Message = caption,
				ReplyID = replyToId
			});

			try
			{
				if (!string.IsNullOrEmpty(video))
				{ 
					await api.SendVideo(chatId, InputFile.FromUri(video),
						caption: caption, replyParameters: replyToId != 0 ? new ReplyParameters { MessageId = replyToId } : null);

					return true;
				}
			}
			catch (Exception ex)
			{
				Log.Error(ex, ex.InnerMessageIfAny());
			}

			return false;
		}
	}
}