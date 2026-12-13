
using Microsoft.Extensions.Configuration;
using Telegram.Bot;
using Telegram.Bot.Polling;
using Telegram.Bot.Types.Enums;
using System.Text;

Console.InputEncoding = Encoding.UTF8;
Console.OutputEncoding = Encoding.UTF8;

// خواندن تنظیمات
var config = new ConfigurationBuilder()
    .AddUserSecrets<Program>()
    .AddEnvironmentVariables()
    .Build();

// تنظیمات تلگرام
var botToken = config["Bot:Token"]
    ?? throw new Exception("Bot Token not found!");

// تنظیمات هوش مصنوعی
var aiKey = config["Ai:ApiKey"]
    ?? throw new Exception("AI API Key not found!");

var baseUrl = config["Ai:BaseUrl"]
    ?? throw new Exception("AI BaseUrl not found!");

var model = config["Ai:Model"]
    ?? throw new Exception("AI Model not found!");

var systemPrompt = config["Ai:SystemPrompt"]
    ?? throw new Exception("System Prompt not found!");

// ساخت کلاینت تلگرام
var bot = new TelegramBotClient(botToken);

// بررسی اتصال بات
var me = await bot.GetMe();

Console.WriteLine($"Bot Started: @{me.Username}");

// ساخت سرویس هوش مصنوعی
var ai = new AiChatService(
    aiKey,
    baseUrl,
    model,
    systemPrompt
);

Console.WriteLine($"AI Configuration: {model}");

// ساخت Handler
var handler = new BotUpdateHandler(
    ai,
    me.Id,
    me.Username ?? ""
);

// مدیریت توقف برنامه
using var cts = new CancellationTokenSource();

Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cts.Cancel();
};

// شروع دریافت پیام‌ها
bot.StartReceiving(
    handler,
    new ReceiverOptions
    {
        AllowedUpdates = [UpdateType.Message]
    },
    cts.Token
);

Console.WriteLine("Waiting for messages...");

try
{
    await Task.Delay(Timeout.Infinite, cts.Token);
}
catch (OperationCanceledException)
{
    Console.WriteLine("Bot Stopped.");
}
