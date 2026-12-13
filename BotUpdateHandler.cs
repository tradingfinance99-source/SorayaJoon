
using Telegram.Bot;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

public class BotUpdateHandler : IUpdateHandler
{
    private readonly AiChatService _ai;
    private readonly long _botId;
    private readonly string _botUsername;

    public BotUpdateHandler(
        AiChatService ai,
        long botId,
        string botUsername)
    {
        _ai = ai;
        _botId = botId;
        _botUsername = botUsername;
    }

    public async Task HandleUpdateAsync(
        ITelegramBotClient botClient,
        Update update,
        CancellationToken cancellationToken)
    {
        if (update.Type != UpdateType.Message)
            return;

        var message = update.Message;

        if (message?.Text is null)
            return;

        // جلوگیری از پاسخ به پیام بات‌ها
        if (message.From?.IsBot == true)
            return;

        // بررسی منشن شدن بات
        bool isMentioned = false;

        if (message.Entities != null)
        {
            foreach (var entity in message.Entities)
            {
                // منشن با @Username
                if (entity.Type == MessageEntityType.Mention)
                {
                    var mentionedUsername = message.Text.Substring(
                        entity.Offset,
                        entity.Length
                    );

                    if (mentionedUsername.Equals(
                        "@" + _botUsername,
                        StringComparison.OrdinalIgnoreCase))
                    {
                        isMentioned = true;
                        break;
                    }
                }

                // منشن مستقیم با شناسه کاربری
                if (entity.Type == MessageEntityType.TextMention &&
                    entity.User?.Id == _botId)
                {
                    isMentioned = true;
                    break;
                }
            }
        }

        // بررسی Reply به پیام بات
        bool isReplyToBot =
            message.ReplyToMessage?.From?.Id == _botId;

        // اگر نه منشن شده و نه به پیامش ریپلای شده، کاری نکن
        if (!isMentioned && !isReplyToBot)
            return;

        var chatId = message.Chat.Id;

        var userName = message.From?.Username
            ?? message.From?.FirstName
            ?? "Unknown";

        Console.WriteLine(
            $"[{chatId}] {userName}: {message.Text}");

        try
        {
            // ارسال پیام به هوش مصنوعی
            var reply = await _ai.ReplyAsync(
                chatId,
                userName,
                message.Text,
                cancellationToken
            );

            if (string.IsNullOrWhiteSpace(reply))
                return;

            // ارسال پاسخ به تلگرام
            await botClient.SendMessage(
                chatId: chatId,
                text: reply,
                cancellationToken: cancellationToken
            );

            Console.WriteLine($"AI: {reply}");
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[AI ERROR] {ex.Message}");
        }
    }

    public Task HandleErrorAsync(
        ITelegramBotClient botClient,
        Exception exception,
        HandleErrorSource source,
        CancellationToken cancellationToken)
    {
        Console.WriteLine(
            $"[TELEGRAM ERROR] {exception.Message}");

        return Task.CompletedTask;
    }
}
