using System.ClientModel;
using Easy.Agent.Extensions;
using Easy.Agent.Options;
using Microsoft.Extensions.AI;
using OpenAI;

public static class AgentSetup
{
    public static WebApplicationBuilder AddNotesAgent(this WebApplicationBuilder builder)
    {
        var configuration = builder.Configuration.GetSection("Agent");

        // Shared and stateless: one client for the whole app. Each goal run builds its agent on top of it.
        IChatClient chatClient = new OpenAIClient(
                new ApiKeyCredential(configuration["ApiKey"] ?? throw new InvalidOperationException("Agent:ApiKey is missing.")),
                new OpenAIClientOptions { Endpoint = new Uri(configuration["Endpoint"] ?? throw new InvalidOperationException("Agent:Endpoint is missing.")) })
            .GetChatClient(configuration["Model"] ?? throw new InvalidOperationException("Agent:Model is missing."))
            .AsIChatClient();

        builder.Services.AddSingleton(
            new UniversalModelContextSetOptions
            {
                ChatInterface = chatClient,      // connecting to llm
            }
        );
        builder.Services.AddScoped<ClockProvider>(); // offered by Qwen4Context to its capability sets
        builder.Services.AddModelContextSet<Qwen4Context>(); // checks each goal's [Uses] against its set's [Allows]

        return builder;
    }
}
