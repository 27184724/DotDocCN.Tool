# DotDocCN.Tool

.NET API 文档中文翻译工具。

## 功能
- 分析任意 C# 项目，提取实际使用的系统库/第三方库类型。
- 自动查找对应程序集的 XML 文档注释。
- 调用本地 Ollama 模型（或其他 OpenAI 兼容端点）将英文摘要翻译为简体中文。
- 生成可复用的翻译缓存（`.zh-CN.xml`）和一份简洁易读的 API 参考文档（`.zh-CN.md`）。
- 共享翻译索引，避免重复劳动。

## 安装
```bash
dotnet tool install --global DotDocCN.Tool

## 使用
dotdoc-cn "你的项目.csproj"

## 配置示例
{
  "ai": {
    "endpoint": "http://localhost:11434/v1",
    "modelId": "llama3.2:latest",
    "timeoutSeconds": 60
  }
}

## 贡献
欢迎提交 PR 共享翻译缓存，详情请见 DotDocCN.Data。