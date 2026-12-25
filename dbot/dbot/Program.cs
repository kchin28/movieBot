using System;
using System.Net.Http;
using System.Threading.Tasks;
using System.Reflection;
using Discord;
using Discord.Commands;
using Discord.Interactions;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;
using dbot.Services;
using dbot.CommandModules;
using dbot.Persistence;
using dbot.Models;

namespace dbot
{
    class Program
    {
        private CommandService commands;
        private InteractionService _interactions;
        private DiscordSocketClient client;
        private IServiceProvider services;
        private IServiceCollection serviceCollection;
        static void Main(string[] args) => new Program().MainAsync(args).GetAwaiter().GetResult();


        public async Task MainAsync(string[] args)
        {
            TokenManager tokenManager;
            if (args.Length == 0)
            {
                tokenManager = new TokenManager();
            }
            else
            {
                tokenManager = new TokenManager(args[0]);
            }

            var discordToken = tokenManager.GetToken(TokenKey.DiscordToken);
            var omdbToken = tokenManager.GetToken(TokenKey.OMDBToken);
            var nominationsFile = tokenManager.GetToken(TokenKey.NominationsFile);
            var votesFile = tokenManager.GetToken(TokenKey.VotesFile);
            Console.WriteLine($"Hello World! {omdbToken} {discordToken}");

            var config = new DiscordSocketConfig
            {
                // Combine AllUnprivileged with any privileged intents your bot needs
                GatewayIntents = GatewayIntents.AllUnprivileged | GatewayIntents.MessageContent | GatewayIntents.GuildMembers
            };

            client = new DiscordSocketClient(config);
            commands = new CommandService();
             _interactions = new InteractionService(client.Rest);
            serviceCollection = new ServiceCollection();
          
            serviceCollection.AddSingleton(new NominationsService(new AutoSerializedDictionary<User, Nomination>(nominationsFile)));
            serviceCollection.AddSingleton(new VotingService(new AutoSerializedDictionary<User, int>(votesFile)));
            serviceCollection.AddSingleton(new OmdbService(omdbToken));
            serviceCollection.AddSingleton(commands);

            services = serviceCollection.BuildServiceProvider();
            await InstallCommands();
            
            // 1. Discover and load all InteractionModuleBase classes in your project
            await _interactions.AddModulesAsync(Assembly.GetEntryAssembly(), services);

            client.Ready += async () =>
            {
                // Registers globally (can take up to 1 hour to propagate)
                // Use RegisterCommandsToGuildAsync(GUILD_ID) for instant updates during testing
                await _interactions.RegisterCommandsGloballyAsync();
            };

            // 3. Route incoming interactions (slash commands, buttons, modals) to the service
            client.InteractionCreated += async (interaction) =>
            {
                var context = new SocketInteractionContext(client, interaction);
                await _interactions.ExecuteCommandAsync(context, services);
            };

            while (true)
            {
                try
                {
                    await client.LoginAsync(Discord.TokenType.Bot, discordToken);
                    await client.StartAsync();
                    await Task.Delay(-1);
                }
                catch (HttpRequestException e)
                {
                    Console.WriteLine(e);
                    await Task.Delay(TimeSpan.FromMinutes(30));
                }
            }
        }

        public async Task InstallCommands() {
            client.MessageReceived += HandleCommand;
            await commands.AddModuleAsync<VotingModule>(services);
            await commands.AddModuleAsync<NominationsModule>(services);
            await commands.AddModuleAsync<ViewModule>(services);
            await commands.AddModuleAsync<InfoModule>(services);
            await commands.AddModuleAsync<HelpModule>(services);
        }

        public async Task HandleCommand(SocketMessage messageParam)
        {
            var message = messageParam as SocketUserMessage;

            // Check the message for null etc 
            if (message == null) return;
            int argPos = 0;

            if (!(message.HasCharPrefix('!', ref argPos) || message.HasMentionPrefix(client.CurrentUser, ref argPos))) return;

            var context = new CommandContext(client, message);
            var result = await commands.ExecuteAsync(context, argPos, services);
            if (!result.IsSuccess)
            {
                Console.WriteLine($"Command failed: {result.ErrorReason}; {result.Error} (Message: {messageParam})");
                await context.Channel.SendMessageAsync(result.ErrorReason);
            }
        }
    }
}

//https://discord.foxbot.me/docs/guides/getting_started/intro.html
//https://discord.foxbot.me/docs/guides/commands/commands.html
//https://docs.stillu.cc/guides/commands/intro.html
