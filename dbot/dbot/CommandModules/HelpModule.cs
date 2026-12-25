using dbot.Services;
using Discord.Interactions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace dbot.CommandModules
{
    public class HelpModule : InteractionModuleBase<SocketInteractionContext>
    {
        private readonly InteractionService _interactionService;
        public HelpModule(InteractionService  interactionService)
        {
            _interactionService = interactionService;
        }

        [SlashCommand("help", "Prints all available commands or details for a specific command")]
        public async Task HelpAsync(
            [Summary("command", "Optional command or command group name to print man page")] string? commandName = null
        )
        {
            
            if(commandName is not null)
            {
                await CommandHelp(commandName);
            }
            else
            {
                await Default();
            }
        }

        public async Task Default()
        {
            var modules = _interactionService.Modules;

            var sb = new StringBuilder();
            sb.AppendLine("Commands:");

            foreach (var module in _interactionService.Modules)
            {
                // If the module is a [Group], list the group name and description
                if (module.IsSlashGroup)
                {
                    sb.AppendLine($"**/{module.SlashGroupName}**: {module.Description}");
                }
                else
                {
                    // Otherwise, list each standalone slash command inside the module
                    foreach (var cmd in module.SlashCommands)
                    {
                        sb.AppendLine($"**/{cmd.Name}**: {cmd.Description}");
                    }
                }
            }

            await RespondAsync(sb.ToString(), ephemeral: true);
        }
        
        private async Task CommandHelp(string commandName)
        {
            // Clean off a leading / if present
            var cleanName = commandName.TrimStart('/');

            // 1. Check if it matches a [Group] module
            var module = _interactionService.Modules.FirstOrDefault(m =>
                m.IsSlashGroup && m.SlashGroupName.Equals(cleanName, StringComparison.OrdinalIgnoreCase));

            if (module is not null)
            {
                var sb = new StringBuilder();
                sb.AppendLine($"Usage information for **/{module.SlashGroupName}** ({module.Description}):");

                foreach (var cmd in module.SlashCommands)
                {
                    var args = FormatParameters(cmd);
                    sb.AppendLine($"• **/{module.SlashGroupName} {cmd.Name} {args}**: {cmd.Description}");
                }

                await RespondAsync(sb.ToString(), ephemeral: true);
                return;
            }

            // 2. Otherwise, check if it matches a specific slash command
            var command = _interactionService.SlashCommands.FirstOrDefault(c =>
                c.Name.Equals(cleanName, StringComparison.OrdinalIgnoreCase));

            if (command is not null)
            {
                var fullName = command.Module.IsSlashGroup
                    ? $"{command.Module.SlashGroupName} {command.Name}"
                    : command.Name;

                var args = FormatParameters(command);
                var sb = new StringBuilder();
                sb.AppendLine($"**/{fullName} {args}**");
                sb.AppendLine(command.Description);

                if (command.Parameters.Any())
                {
                    sb.AppendLine("\n**Parameters:**");
                    foreach (var param in command.Parameters)
                    {
                        var req = param.IsRequired ? "required" : "optional";
                        sb.AppendLine($"• `{param.Name}` ({req}): {param.Description}");
                    }
                }

                await RespondAsync(sb.ToString(), ephemeral: true);
                return;
            }

            await RespondAsync($"Command `{commandName}` not found!", ephemeral: true);
        }

        private static string FormatParameters(SlashCommandInfo command)
        {
            return string.Join(" ", command.Parameters.Select(p => p.IsRequired ? $"<{p.Name}>" : $"[{p.Name}]"));
        }
    }
}
