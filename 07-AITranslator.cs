using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Zc.DotDocCN;
using Zc.DotDocCN.Utils;

namespace Zc.DocDocCN.Translators;

public class AITranslator
{
    private readonly IChatCompletionService _chatService;

    public AITranslator(DotDocConfig.AiConfig aiConfig)
    {
        var builder = Kernel.CreateBuilder();

#pragma warning disable SKEXP0010
        builder.AddOpenAIChatCompletion(
            modelId: aiConfig.ModelId,
            apiKey: "not-needed",
            endpoint: new Uri(aiConfig.Endpoint)
        );
#pragma warning restore SKEXP0010

        var kernel = builder.Build();
        _chatService = kernel.GetRequiredService<IChatCompletionService>();
    }

    public async Task<string> TranslateAsync(string englishText)
    {
        if (string.IsNullOrWhiteSpace(englishText) || englishText.ContainsChinese())
            return englishText;

        var systemPrompt = @"你是一位资深C#技术专家和本地化工程师。请将以下英文技术文档摘要翻译成中文。

要求：
1. 术语必须准确（例如：'delegate' -> '委托', 'nullable' -> '可空', 'asynchronous' -> '异步'）。
2. **必须使用简体中文，禁止使用繁体中文。** 所有标点符号使用全角中文标点（如句号用“。”）。
3. 保持简洁、专业的技术文档风格。
4. 直接返回翻译后的文本，不要包含任何额外解释、注释或原文，也不要添加“翻译：”等前缀。
5. 如果原文本身已经是简体中文，直接返回原文；如果是繁体中文，转换为简体中文。";

        var chatHistory = new ChatHistory();
        chatHistory.AddSystemMessage(systemPrompt);
        chatHistory.AddUserMessage($"原文：\n{englishText}");

        try
        {
            var response = await _chatService.GetChatMessageContentAsync(chatHistory);
            return response.Content?.Trim() ?? englishText;
        }
        catch
        {
            return englishText;
        }
    }
}