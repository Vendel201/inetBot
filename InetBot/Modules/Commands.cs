using Discord;
using Discord.Net;
using Discord.Rest;
using Discord.WebSocket;
using InetBot.Data;
using InetBot.Data.Bootrom;
using InetBot.Data.Pretendo;
using Newtonsoft.Json;
using Serilog.Core;
using System;
using System.Diagnostics.Metrics;
using System.Drawing;
using System.Net.NetworkInformation;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using static InetBot.Data.PregeneratedRegex;
using static InetBot.Data.User;
using Color = Discord.Color;


namespace InetBot.Modules
{
    public class Commands
    {
        public Logger log;

        public EmbedBuilder returnEmbedBuilder;
        public ComponentBuilder returnComponentBuilder;
        public ulong returnMessageID;

        public bool isSlashCommand = false;
        bool userHasPerms = false;

        public GamerBoard gamerBoard = new GamerBoard();
        bool matchInProgress = false;

        SocketSlashCommand _command;
        public SocketMessage _message;

        IUserMessage[] lastPingMessage = new IUserMessage[6];

        public SocketUser _user;
        SocketUserMessage _userMessage;
        SocketGuild _guild;

        string by = "";
        string valueID = "";
        SocketTextChannel channel = null;

        readonly string[] modCommands = [
            "ban", "unban", "kick", "unkick",
            "mute", "unmute", "nohelp", "yeshelp",
            "warn", "unwarn", "getpunishments", "accept",
            "deny", "role", "prune"
        ];
        readonly string[] commands = [
            "ban", "unban", "kick", "unkick",
            "mute", "unmute", "nohelp", "yeshelp",
            "warn", "unwarn", "getpunishments", "deny",
            "accept", "help", "rule", "prune", "rules",
            "say", "ping", "format", "formatbutgood",
            "formst", "formatting", "sd", "sdcard",
            "fileextension", "piracy", "piracybutgood", "tnips",
            "panel", "panels", "ips", "tn",
            "pretendo", "citra", "emulator", "emulation",
            "guide", "3ds", "n3ds", "cat",
            "dog", "otter", "bird", "birb",
            "balance", "no", "leaderboard", "lfg",
            "match", "bootromerror"
        ];
        readonly string[] infoCommands = [
            "format", "formatbutgood", "formst", "formatting",
            "sd", "sdcard", "fileextension", "piracy",
            "piracybutgood", "tnips", "panel", "panels",
            "ips", "tn", "pretendo", "citra",
            "emulator", "emulation", "3ds", "n3ds"
        ];

        public SocketTextChannel _modChannel;

        //3ds:
        public ulong modChannelID = 259878856507392001;
        //tsd:
        //public ulong modChannelID = 440118112977944578;

        //
        // Summary:
        //     Handle a SocketSlashCommand.
        public async Task HandleCommand(SocketSlashCommand command, SocketGuild guild, DiscordSocketClient client)
        {
            if (!command.CommandName.Contains("match"))
            {
                if (!modCommands.Any(command.CommandName.Contains)) await command.DeferAsync(false);
                else await command.DeferAsync(true);
            }
            if (gamerBoard.gameMatch != null)
            {
                await command.DeferAsync(false);
            }

            RestGuild restGuild = client.Rest.GetGuildAsync(guild.Id).Result;

            _command = command;
            _user = command.User;

            isSlashCommand = true;

            string reason;
            SocketGuildUser guildUser;

            SocketGuildUser guildUser1 = _user as SocketGuildUser;

            _modChannel = guild.GetTextChannel(modChannelID);

            ulong id;

            Console.Write(DateTime.Now.ToString() + " - ");
            Console.ForegroundColor = ConsoleColor.Green;
            Console.Write("Slash command sent! ");
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.Write("'" + command.Data.Name + "' ");
            Console.ForegroundColor = ConsoleColor.Blue;
            Console.Write("'" + command.User.Username + "'\n");
            Console.ResetColor();

            


            foreach (var item in guildUser1.Roles)
            {
                if (item.Id == 248505026471919618 || item.Id == 259871228406267905) userHasPerms = true;
            }

            switch (command.Data.Name)
            {
                case "ban":
                    guildUser = (SocketGuildUser)command.Data.Options.First().Value;
                    reason = (string)command.Data.Options.ElementAt(1);

                    await HandleBanCommand(guildUser, reason, guild);
                    break;
                case "unban":
                    ulong guildUserId = ulong.Parse(command.Data.Options.First().Value.ToString());

                    await HandleUnbanCommand(guildUserId, guild, client);
                    break;
                case "kick":
                    guildUser = (SocketGuildUser)command.Data.Options.First().Value;
                    reason = (string)command.Data.Options.ElementAt(1);

                    await HandleKickCommand(guildUser, reason, guild);
                    break;
                case "unkick":
                    guildUser = null;
                    by = command.Data.Options.First().Name;
                    if (by == "user") guildUser = (SocketGuildUser)command.Data.Options.First().Options.First().Value;
                    valueID = null;
                    if (by == "id") valueID = (string)command.Data.Options.First().Options.First().Value;

                    await HandleUnkickCommand(guildUser, by, valueID, guild);
                    break;
                case "mute":
                    guildUser = (SocketGuildUser)command.Data.Options.First().Value;
                    string duration = (string)command.Data.Options.ElementAt(1);
                    reason = (string)command.Data.Options.ElementAt(2);

                    await HandleMuteCommand(guildUser, duration, reason, guild);
                    break;
                case "unmute":
                    guildUser = (SocketGuildUser)command.Data.Options.First().Value;

                    await HandleUnmuteCommand(guildUser, guild);
                    break;
                case "prune":
                    guildUser = null;
                    by = command.Data.Options.First().Name;
                    if (by == "user") guildUser = (SocketGuildUser)command.Data.Options.First().Options.First().Value;
                    channel = null;
                    if (by == "channel") channel = (SocketTextChannel)command.Data.Options.First().Options.First().Value;
                    long amount = (long)command.Data.Options.First().Options.ElementAt(1).Value;

                    await HandlePruneCommand(guildUser, by, channel, guild, amount);
                    break;
                case "nohelp":
                    guildUser = (SocketGuildUser)command.Data.Options.First().Value;
                    reason = (string)command.Data.Options.ElementAt(1);

                    await HandleNohelpCommand(guildUser, guild, reason);
                    break;
                case "yeshelp":
                    guildUser = (SocketGuildUser)command.Data.Options.First().Value;

                    await HandleYeshelpCommand(guildUser, guild);
                    break;
                case "warn":
                    guildUser = (SocketGuildUser)command.Data.Options.First().Value;
                    reason = (string)command.Data.Options.ElementAt(1);

                    await HandleWarnCommand(guildUser, reason, guild);
                    break;
                case "unwarn":
                    guildUser = null;
                    by = command.Data.Options.First().Name;
                    if (by == "user") guildUser = (SocketGuildUser)command.Data.Options.First().Options.First().Value;
                    valueID = null;
                    if (by == "id") valueID = (string)command.Data.Options.First().Options.First().Value;

                    await HandleUnwarnCommand(guildUser, by, valueID, guild);
                    break;
                case "getpunishments":
                    guildUser = null;
                    by = command.Data.Options.First().Name;
                    if (by == "target" || by == "moderator") guildUser = (SocketGuildUser)command.Data.Options.First().Options.First().Value;
                    valueID = null;
                    if (by == "id") valueID = (string)command.Data.Options.First().Options.First().Value;

                    await HandleGetpunishmentsCommand(guildUser, by, valueID, guild);
                    break;
                case "role":
                    string action = command.Data.Options.First().Name;
                    guildUser = (SocketGuildUser)command.Data.Options.First().Options.First().Value;
                    IRole role = (IRole)command.Data.Options.First().Options.ElementAt(1).Value;

                    await HandleRoleCommand(action, guildUser, role);
                    break;
                case "deny":
                    id = ulong.Parse(command.Data.Options.First().Value.ToString());
                    await HandleDenyCommand(id, guild);
                    break;
                case "accept":
                    id = ulong.Parse(command.Data.Options.First().Value.ToString());
                    await HandleAcceptCommand(id, guild);
                    break;
                case "match":
                    string game = command.Data.Options.First().Name;
                    await HandleMatchCommand(game, guild, restGuild);
                    break;
                case "bootromerror":
                    SocketSlashCommandDataOption subcommand = command.Data.Options.First();
                    string errorparsetype = subcommand.Name;
                    string code = string.Join("", subcommand.Options.Select(g => g.Value.ToString()).ToArray());
                    await HandleBootromErrorCommand(errorparsetype, code);
                    break;
                case "help":
                    guildUser = command.User as SocketGuildUser;
                    await HandleHelpCommand(guildUser);
                    break;
            }
        }

        //
        // Summary:
        //     Handle a SocketMessage command.
        public async Task HandleCommand(SocketMessage message, SocketGuild guild, DiscordSocketClient client)
        {
            _message = message;
            _user = message.Author;
            _userMessage = message as SocketUserMessage;
            _guild = guild;

            isSlashCommand = false;

            string msg = message.Content.Remove(0, 1);
            string cmd = msg.Split(" ")[0].ToLower();

            if (cmd == "") return;

            if (modCommands.Any(cmd.Contains) && _user.IsBot)
            {
                return;
            }

            string reason;
            SocketGuildUser guildUser;

            SocketGuildUser guildUser1 = _user as SocketGuildUser;


            _modChannel = guild.GetTextChannel(modChannelID);

            log.Write(Serilog.Events.LogEventLevel.Information, $"? command sent! '{msg}' '{_user.Username}'");

            //Console.Write(DateTime.Now.ToString() + " - ");
            //Console.ForegroundColor = ConsoleColor.Green;
            //Console.Write("? command sent! ");
            //Console.ForegroundColor = ConsoleColor.Yellow;
            //Console.Write("'" + cmd + "' ");
            //Console.ForegroundColor = ConsoleColor.Blue;
            //Console.Write("'" + _user.Username + "'\n");
            //Console.ResetColor();

            ulong id;

            foreach (var item in guildUser1.Roles)
            {
                if (item.Id == 248505026471919618 || item.Id == 259871228406267905) userHasPerms = true;
            }

            EmbedBuilder noPermissionBuilder = new EmbedBuilder()
                .WithAuthor($"{_user.Username} [{_user.Id}]", _user.GetAvatarUrl() ?? _user.GetDefaultAvatarUrl())
                .WithTitle("__No permission!__")
                .WithDescription($"You do not have access to the command `?{cmd}`")
                .WithColor(Color.Red);

            if (char.IsLetterOrDigit(cmd[0]))
            {
                //if (infoCommands.Any(cmd.Equals))
                //{
                //    Console.WriteLine("weowowo");
                //    EmbedBuilder nohelpBuilder = new EmbedBuilder()
                //        .WithAuthor($"{_user.Username} [{_user.Id}]", _user.GetAvatarUrl() ?? _user.GetDefaultAvatarUrl())
                //        .WithTitle("__No permission!__")
                //        .WithDescription($"You do not have access to the command `?{cmd}` because you are nohelped.")
                //        .WithColor(Color.Red);

                //    await _userMessage.ReplyAsync(embed: nohelpBuilder.Build());
                //    return;
                //}

                switch (cmd)
                {
                    case "ban":
                    case "bean":
                        if (!guildUser1.GuildPermissions.BanMembers)
                        {
                            await _userMessage.ReplyAsync(embed: noPermissionBuilder.Build());
                            return;
                        }

                        if (message.Content.Length <= 5)
                        {
                            var errorBuilder = new EmbedBuilder()
                                .WithAuthor($"{message.Author.Username} [{message.Author.Id}]", message.Author.GetAvatarUrl() ?? message.Author.GetDefaultAvatarUrl())
                                .WithTitle("__Syntax:__")
                                .WithDescription($"`?ban <@user> <reason>`\n?ban <@177732626424135680> Said he would never post otters again.")
                                .WithColor(Color.Red)
                                .WithCurrentTimestamp();

                            await _userMessage.ReplyAsync(embed: errorBuilder.Build());
                            return;
                        }

                        if (message.Content.Length == 26)
                        {
                            var errorBuilder = new EmbedBuilder()
                                .WithAuthor($"{message.Author.Username} [{message.Author.Id}]", message.Author.GetAvatarUrl() ?? message.Author.GetDefaultAvatarUrl())
                                .WithTitle("__No reason provided!__")
                                .WithDescription($":prohibited: Please provide a reason!")
                                .WithColor(Color.Red)
                                .WithCurrentTimestamp();

                            await _userMessage.ReplyAsync(embed: errorBuilder.Build());
                            return;
                        }

                        guildUser = message.MentionedUsers.First() as SocketGuildUser;
                        reason = message.Content.Remove(0, 27);

                        await HandleBanCommand(guildUser, reason, guild);
                        break;
                    case "unban":
                        if (!guildUser1.GuildPermissions.BanMembers)
                        {
                            await _userMessage.ReplyAsync(embed: noPermissionBuilder.Build());
                            return;

                        }

                        if (message.Content.Length <= 7)
                        {
                            var errorBuilder = new EmbedBuilder()
                                .WithAuthor($"{message.Author.Username} [{message.Author.Id}]", message.Author.GetAvatarUrl() ?? message.Author.GetDefaultAvatarUrl())
                                .WithTitle("__Syntax:__")
                                .WithDescription($"`?unban <user id>`\n?unban 177732626424135680")
                                .WithColor(Color.Red)
                                .WithCurrentTimestamp();

                            await _userMessage.ReplyAsync(embed: errorBuilder.Build());
                            return;
                        }

                        ulong guildUserId = ulong.Parse(message.Content.Remove(0, 7));
                        await HandleUnbanCommand(guildUserId, guild, client);
                        break;
                    case "kick":
                        if (!guildUser1.GuildPermissions.KickMembers)
                        {
                            await _userMessage.ReplyAsync(embed: noPermissionBuilder.Build());
                            return;

                        }

                        if (message.Content.Length <= 6)
                        {
                            var errorBuilder = new EmbedBuilder()
                                .WithAuthor($"{message.Author.Username} [{message.Author.Id}]", message.Author.GetAvatarUrl() ?? message.Author.GetDefaultAvatarUrl())
                                .WithTitle("__Syntax:__")
                                .WithDescription($"`?kick <@user> <reason>`\n?kick <@177732626424135680> Didnt post a daily otter picture.")
                                .WithColor(Color.Red)
                                .WithCurrentTimestamp();

                            await _userMessage.ReplyAsync(embed: errorBuilder.Build());
                            return;
                        }

                        if (message.Content.Length == 27)
                        {
                            var errorBuilder = new EmbedBuilder()
                                .WithAuthor($"{message.Author.Username} [{message.Author.Id}]", message.Author.GetAvatarUrl() ?? message.Author.GetDefaultAvatarUrl())
                                .WithTitle("__No reason provided!__")
                                .WithDescription($":prohibited: Please provide a reason!")
                                .WithColor(Color.Red)
                                .WithCurrentTimestamp();

                            await RespondToTextCommand(errorBuilder);
                            return;
                        }

                        guildUser = message.MentionedUsers.First() as SocketGuildUser;
                        reason = message.Content.Remove(0, 28);

                        await HandleKickCommand(guildUser, reason, guild);
                        break;
                    case "unkick":
                        if (!guildUser1.GuildPermissions.KickMembers)
                        {
                            await _userMessage.ReplyAsync(embed: noPermissionBuilder.Build());
                            return;

                        }

                        if (message.Content.Length <= 8)
                        {
                            var errorBuilder = new EmbedBuilder()
                                .WithAuthor($"{message.Author.Username} [{message.Author.Id}]", message.Author.GetAvatarUrl() ?? message.Author.GetDefaultAvatarUrl())
                                .WithTitle("__Syntax:__")
                                .WithDescription($"`?unkick user/id <@user/punishment id>`\n?unkick <@177732626424135680>\n?unkick 5")
                                .WithColor(Color.Red)
                                .WithCurrentTimestamp();

                            await _userMessage.ReplyAsync(embed: errorBuilder.Build());
                            return;
                        }

                        guildUser = null;
                        by = message.Content.Remove(0, 8).Split(" ")[0];
                        if (by == "user") guildUser = message.MentionedUsers.First() as SocketGuildUser;
                        valueID = null;
                        if (by == "id") valueID = message.Content.Remove(0, 8).Split(" ")[1];

                        await HandleUnkickCommand(guildUser, by, valueID, guild);
                        break;
                    case "mute":
                        if (!guildUser1.GuildPermissions.ModerateMembers)
                        {
                            await _userMessage.ReplyAsync(embed: noPermissionBuilder.Build());
                            return;
                        }

                        if (message.Content.Length <= 6)
                        {
                            var errorBuilder = new EmbedBuilder()
                                .WithAuthor($"{message.Author.Username} [{message.Author.Id}]", message.Author.GetAvatarUrl() ?? message.Author.GetDefaultAvatarUrl())
                                .WithTitle("__Syntax:__")
                                .WithDescription($"`?mute <@user> <duration> <reason>`\n?mute <@177732626424135680> 10m Spamming furry memes.")
                                .WithColor(Color.Red)
                                .WithCurrentTimestamp();

                            await _userMessage.ReplyAsync(embed: errorBuilder.Build());
                            return;
                        }

                        if (message.Content.Length == 27)
                        {
                            var errorBuilder = new EmbedBuilder()
                                .WithAuthor($"{message.Author.Username} [{message.Author.Id}]", message.Author.GetAvatarUrl() ?? message.Author.GetDefaultAvatarUrl())
                                .WithTitle("__No reason provided!__")
                                .WithDescription($":prohibited: Please provide a reason!")
                                .WithColor(Color.Red)
                                .WithCurrentTimestamp();

                            await RespondToTextCommand(errorBuilder);
                            return;
                        }

                        guildUser = message.MentionedUsers.First() as SocketGuildUser;
                        var duration = message.Content.Remove(0, 28).Split(" ")[0];
                        reason = message.Content.Remove(0, 28 + duration.Length + 1);

                        await HandleMuteCommand(guildUser, duration, reason, guild);
                        break;
                    case "unmute":
                        if (!guildUser1.GuildPermissions.ModerateMembers)
                        {
                            await _userMessage.ReplyAsync(embed: noPermissionBuilder.Build());
                            return;
                        }

                        if (message.Content.Length <= 8)
                        {
                            var errorBuilder = new EmbedBuilder()
                                .WithAuthor($"{message.Author.Username} [{message.Author.Id}]", message.Author.GetAvatarUrl() ?? message.Author.GetDefaultAvatarUrl())
                                .WithTitle("__Syntax:__")
                                .WithDescription($"`?unmute <@user>\n`?unmute <@177732626424135680>")
                                .WithColor(Color.Red)
                                .WithCurrentTimestamp();

                            await _userMessage.ReplyAsync(embed: errorBuilder.Build());
                            return;
                        }

                        guildUser = message.MentionedUsers.First() as SocketGuildUser;

                        await HandleUnmuteCommand(guildUser, guild);
                        break;
                    case "nohelp":
                        if (!guildUser1.GuildPermissions.KickMembers)
                        {
                            await _userMessage.ReplyAsync(embed: noPermissionBuilder.Build());
                            return;
                        }

                        if (message.Content.Length <= 7)
                        {
                            var errorBuilder = new EmbedBuilder()
                                .WithAuthor($"{message.Author.Username} [{message.Author.Id}]", message.Author.GetAvatarUrl() ?? message.Author.GetDefaultAvatarUrl())
                                .WithTitle("__Syntax:__")
                                .WithDescription($"`?nohelp <@user>`\n?nohelp <@177732626424135680>.")
                                .WithColor(Color.Red)
                                .WithCurrentTimestamp();

                            await _userMessage.ReplyAsync(embed: errorBuilder.Build());
                            return;
                        }

                        guildUser = message.MentionedUsers.First() as SocketGuildUser;
                        reason = message.Content.Remove(0, 28).Split(" ")[0];

                        await HandleNohelpCommand(guildUser, guild, reason);
                        break;
                    case "yeshelp":
                        if (!guildUser1.GuildPermissions.KickMembers)
                        {
                            await _userMessage.ReplyAsync(embed: noPermissionBuilder.Build());
                            return;
                        }

                        if (message.Content.Length <= 7)
                        {
                            var errorBuilder = new EmbedBuilder()
                                .WithAuthor($"{message.Author.Username} [{message.Author.Id}]", message.Author.GetAvatarUrl() ?? message.Author.GetDefaultAvatarUrl())
                                .WithTitle("__Syntax:__")
                                .WithDescription($"`?yeshelp <@user>`\n?yeshelp <@177732626424135680>.")
                                .WithColor(Color.Red)
                                .WithCurrentTimestamp();

                            await _userMessage.ReplyAsync(embed: errorBuilder.Build());
                            return;
                        }

                        guildUser = message.MentionedUsers.First() as SocketGuildUser;

                        await HandleYeshelpCommand(guildUser, guild);
                        break;
                    case "warn":
                        if (!guildUser1.GuildPermissions.KickMembers)
                        {
                            await _userMessage.ReplyAsync(embed: noPermissionBuilder.Build());
                            return;

                        }

                        if (message.Content.Length <= 5)
                        {
                            var errorBuilder = new EmbedBuilder()
                                .WithAuthor($"{message.Author.Username} [{message.Author.Id}]", message.Author.GetAvatarUrl() ?? message.Author.GetDefaultAvatarUrl())
                                .WithTitle("__Syntax:__")
                                .WithDescription($"`?warn <@user> <reason>`\n?warn <@177732626424135680> Sending a risque meme.")
                                .WithColor(Color.Red)
                                .WithCurrentTimestamp();

                            await _userMessage.ReplyAsync(embed: errorBuilder.Build());
                            return;
                        }

                        if (message.Content.Length == 27)
                        {
                            var errorBuilder = new EmbedBuilder()
                                .WithAuthor($"{message.Author.Username} [{message.Author.Id}]", message.Author.GetAvatarUrl() ?? message.Author.GetDefaultAvatarUrl())
                                .WithTitle("__No reason provided!__")
                                .WithDescription($":prohibited: Please provide a reason!")
                                .WithColor(Color.Red)
                                .WithCurrentTimestamp();

                            await RespondToTextCommand(errorBuilder);
                            return;
                        }

                        guildUser = message.MentionedUsers.First() as SocketGuildUser;
                        reason = message.Content.Remove(0, 28);

                        await HandleWarnCommand(guildUser, reason, guild);
                        break;
                    case "unwarn":
                        if (!guildUser1.GuildPermissions.KickMembers)
                        {
                            await _userMessage.ReplyAsync(embed: noPermissionBuilder.Build());
                            return;

                        }

                        if (message.Content.Length <= 8)
                        {
                            var errorBuilder = new EmbedBuilder()
                                .WithAuthor($"{message.Author.Username} [{message.Author.Id}]", message.Author.GetAvatarUrl() ?? message.Author.GetDefaultAvatarUrl())
                                .WithTitle("__Syntax:__")
                                .WithDescription($"`?unwarn user/id <@user/punishment id>`\n?unwarn <@177732626424135680>\n?unwarn 68")
                                .WithColor(Color.Red)
                                .WithCurrentTimestamp();

                            await _userMessage.ReplyAsync(embed: errorBuilder.Build());
                            return;
                        }

                        guildUser = null;
                        by = message.Content.Remove(0, 8).Split(" ")[0];
                        if (by == "user") guildUser = message.MentionedUsers.First() as SocketGuildUser;
                        valueID = null;
                        if (by == "id") valueID = message.Content.Remove(0, 8).Split(" ")[1];

                        await HandleUnwarnCommand(guildUser, by, valueID, guild);
                        break;
                    case "getpunishments":
                        if (!guildUser1.GuildPermissions.KickMembers)
                        {
                            await _userMessage.ReplyAsync(embed: noPermissionBuilder.Build());
                            return;

                        }

                        if (message.Content.Length <= 16)
                        {
                            var errorBuilder = new EmbedBuilder()
                                .WithAuthor($"{message.Author.Username} [{message.Author.Id}]", message.Author.GetAvatarUrl() ?? message.Author.GetDefaultAvatarUrl())
                                .WithTitle("__Syntax:__")
                                .WithDescription($"`?getpunishments mod/target/id <@mod/@target/punishment id>`\n?getpunishments mod <@177732626424135680>\n?getpunishments target <@246050963922616320>\n?getpunishments id 45")
                                .WithColor(Color.Red)
                                .WithCurrentTimestamp();

                            await _userMessage.ReplyAsync(embed: errorBuilder.Build());
                            return;
                        }

                        guildUser = null;
                        by = message.Content.Remove(0, 16).Split(" ")[0];
                        if (by == "mod") by = "moderator";
                        if (by == "target" || by == "moderator") guildUser = message.MentionedUsers.First() as SocketGuildUser;
                        valueID = null;
                        if (by == "id") valueID = message.Content.Remove(0, 16).Split(" ")[1];

                        await HandleGetpunishmentsCommand(guildUser, by, valueID, guild);
                        break;
                    case "deny":
                        if (!userHasPerms)
                        {
                            await _userMessage.ReplyAsync(embed: noPermissionBuilder.Build());
                            return;
                        }

                        if (message.Content.Length <= 5)
                        {
                            var errorBuilder = new EmbedBuilder()
                                .WithAuthor($"{message.Author.Username} [{message.Author.Id}]", message.Author.GetAvatarUrl() ?? message.Author.GetDefaultAvatarUrl())
                                .WithTitle("__No member provided!__")
                                .WithDescription($":prohibited: Please provide a member!")
                                .WithColor(Color.Red)
                                .WithCurrentTimestamp();

                            await RespondToTextCommand(errorBuilder);
                            return;
                        }

                        id = ulong.Parse(message.Content.Remove(0, 6));

                        await HandleDenyCommand(id, guild);
                        break;
                    case "accept":
                        if (!userHasPerms)
                        {
                            await _userMessage.ReplyAsync(embed: noPermissionBuilder.Build());
                            return;
                        }

                        if (message.Content.Length <= 7)
                        {
                            var errorBuilder = new EmbedBuilder()
                                .WithAuthor($"{message.Author.Username} [{message.Author.Id}]", message.Author.GetAvatarUrl() ?? message.Author.GetDefaultAvatarUrl())
                                .WithTitle("__No member provided!__")
                                .WithDescription($":prohibited: Please provide a member!")
                                .WithColor(Color.Red)
                                .WithCurrentTimestamp();

                            await RespondToTextCommand(errorBuilder);
                            return;
                        }

                        id = ulong.Parse(message.Content.Remove(0, 8));

                        await HandleAcceptCommand(id, guild);
                        break;
                    case "help":
                        guildUser = message.Author as SocketGuildUser;
                        await HandleHelpCommand(guildUser);
                        break;
                    case "rule":
                    case "rules":
                        long bet = 0;
                        int rule = 1000;
                        try
                        {
                            rule = int.Parse(message.Content.Split(" ")[1]);
                        }
                        catch (Exception ex)
                        {

                        }
                        try
                        {
                            bet = long.Parse(message.Content.Split(" ")[2]);

                        }
                        catch (Exception ex)
                        {

                        }

                        await HandleRulesCommand(rule, bet, guildUser1);
                        break;
                    case "balance":
                    case "bank":
                        await HandleBalanceCommand();

                        break;
                    case "leaderboard":
                        await HandleLeaderboardCommand();

                        break;
                    case "say":
                        if (!guildUser1.GuildPermissions.KickMembers)
                        {
                            await _userMessage.ReplyAsync(embed: noPermissionBuilder.Build());
                            return;
                        }

                        await HandleSayCommand();
                        break;
                    case "no":
                        await HandleNoCommand();
                        break;
                    case "ping":
                        await HandlePingCommand();
                        break;
                    case "format":
                    case "formst":
                    case "formatting":
                        await HandleFormatCommand();
                        break;
                    case "formatbutgood":
                        await HandleFormatbutgoodCommand();
                        break;
                    case "sd":
                    case "sdcard":
                        string subcommand = "";
                        if (message.Content.Length > cmd.Length + 2) subcommand = message.Content.Remove(0, cmd.Length + 2);

                        await HandleSDCommand(subcommand);
                        break;
                    case "fileextension":
                    case "extension":
                        await HandleFileExtensionCommand();
                        break;
                    case "piracy":
                        await HandlePiracyCommand();
                        break;
                    case "piracybutgood":
                        await HandlePiracybutgoodCommand();
                        break;
                    case "tnips":
                    case "panel":
                    case "panels":
                    case "ips":
                    case "tn":
                        await HandleScreenCommand();
                        break;
                    case "pretendo":
                        await HandlePretendoCommand();
                        break;
                    case "citra":
                    case "emulator":
                    case "emulation":
                        await HandleCitraCommand();
                        break;
                    case "vguides":
                    case "vguide":
                        await HandleGuideCommand("vguide");
                        break;
                    case "guide":
                        string section = "";
                        if (message.Content.Length > 7) section = message.Content.Remove(0, 7);

                        await HandleGuideCommand(section);
                        break;
                    case "transfer":
                        await HandleGuideCommand("transfer");
                        break;
                    case "regionchange":
                        await HandleGuideCommand("regionchange");
                        break;
                    case "model":
                        string model = "";
                        if (message.Content.Length > 7) model = message.Content.Remove(0, 7);
                        await HandleModelCommand(model);
                        break;
                    case "n3ds":
                        await HandleDiffCommand();
                        break;
                    case "n2dsxl":
                        await HandleN2DSXLCommand();
                        break;
                    case "n2dsxlbutgood":
                        await HandleN2DSXLButGoodCommand();
                        break;
                    case "2ds":
                        await Handle2DSCommand();
                        break;
                    case "cleaninty":
                    case "soap":
                        await HandleCleanintyCommand();
                        break;
                    case "soapbutgood":
                        await HandleSoapButGoodCommand();
                        break;
                    case "soapbutbad":
                        await HandleSoapButBadCommand();
                        break;
                    case "mkey":
                        await HandleMkeyCommand();
                        break;
                    case "hardwaretest":
                    case "hwt":
                    case "hwtest":
                        await HandleHwtCommand();
                        break;
                    case "dump":
                    case "dumping":
                        await HandleDumpingCommand();
                        break;
                    case "finalizing":
                    case "finalising":
                    case "finalize":
                    case "finalise":
                        await HandleFinalizingCommand();
                        break;
                    case "corrupt":
                    case "corrupted":
                    case "fixer":
                    case "fcg":
                        await HandleCorruptCommand();
                        break;
                    case "bsu":
                        await HandleBlackScreenCommand();
                        break;
                    case "dsmu":
                        await HandleDSModeUnbrickCommand();
                        break;
                    case "restore":
                    case "restoring":
                    case "update":
                    case "updating":
                        await HandleRestoreUpdateCommand();
                        break;
                    case "luma":
                        await HandleLumaCommand();
                        break;
                    case "models":
                        await HandleModelsCommand();
                        break;
                    case "ctrtransfer":
                    case "ctrt":
                        await HandleCtrTransferCommand();
                        break;
                    case "manualctrtransfer":
                    case "manualctrt":
                    case "mctrt":
                        await HandleManualCTRTransferCommand();
                        break;
                    case "movable":
                    case "movablemoveover":
                    case "mm":
                        await HandleMovableCommand();
                        break;
                    case "missing":
                    case "missingtitles":
                        await HandleMissingTitlesCommand();
                        break;
                    case "titlefixer":
                        await HandleTitleFixerCommand();
                        break;
                    case "ctrcheck":
                    case "windows":
                        await HandleCTRCheckCommand();
                        break;
                    case "things":
                    case "ttd":
                        await HandleThingsCommand();
                        break;
                    case "mid0":
                        await HandleMultipleID0Command();
                        break;
                    case "mid1":
                        await HandleMultipleID1Command();
                        break;
                    case "integrity":
                    case "checksd":
                        await HandleIntegrityCommand();
                        break;
                    case "validrive":
                    case "fakesd":
                        await HandleValidriveCommand();
                        break;
                    case "ntrboot":
                        await HandleNTRBootCommand();
                        break;
                    case "uninstallapps":
                    case "uninstallapp":
                        await HandleUninstallAppsCommand();
                        break;
                    case "ftp":
                    case "ftpd":
                        await HandleFTPCommand();
                        break;
                    case "essential":
                    case "essentialdumper":
                    case "idk":
                        await HandleEssentialCommand();
                        break;
                    case "backup":
                        await HandleBackupCommand();
                        break;
                    case "nnid":
                    case "nnidunlink":
                    case "unlinknnid":
                    case "nnidont":
                        await HandleNNIDCommand();
                        break;
                    case "locale":
                    case "extendedlocale":
                        await HandleLocaleCommand();
                        break;
                    case "faketik":
                        await HandleFaketikCommand();
                        break;
                    case "atob":
                    case "a9lhtob9s":
                        await HandleA9LHCommand();
                        break;
                    case "ltob":
                    case "lumatob9s":
                        await HandleLumatoB9SCommand();
                        break;
                    case "b9s":
                        await HandleUpdatingB9SCommand();
                        break;
                    case "stealthluma":
                    case "stealth":
                        await HandleStealthLumaCommand();
                        break;
                    case "3dsbank":
                        await Handle3DSBankCommand();
                        break;
                    case "bmbt":
                        await HandleBareMetalButtonTesterCommand();
                        break;
                    case "pretendosupport":
                        await HandlePretendoSupportCommand();
                        break;
                    case "3deyellower":
                    case "yellow":
                    case "bananascreen":
                        await Handle3DeyellowerCommand();
                        break;
                    case "rebuild":
                    case "rebuilddb":
                        await HandleRebuildCommand();
                        break;
                    case "uninstallcfw":
                        await HandleUninstallCFWCommand();
                        break;
                    case "gatekeeper":
                    case "unsigned":
                    case "unsignedfile":
                    case "unsignedapp":
                        await HandleGatekeeperCommand();
                        break;
                    case "wireless":
                    case "streaming":
                    case "stream":
                    case "wirelessstreaming":
                    case "wirelessstream":
                        await HandleWirelessStreamingCommand();
                        break;
                    case "jumpstart":
                    case "jump":
                        await HandleJumpStartCommand();
                        break;
                    case "customkeyboard":
                    case "customkey":
                    case "keyboard":
                        await HandleCustomKeyboardCommand();
                        break;
                    case "keyboardunbrick":
                    case "keyunbrick":
                    case "swkbdunbrick":
                        await HandleKeyboardUnbrickCommand();
                        break;
                    case "nh":
                    case "nintendohomebrew":
                    case "homebrew":
                        await HandleNHCommand();
                        break;
                    case "dsi":
                        await HandleDSICommand();
                        break;
                    case "links":
                        await HandleLinksCommand();
                        break;
                    case "discord":
                        await HandleDiscordCommand();
                        break;
                    case "cat":
                        await HandleCatCommand();
                        break;
                    case "dog":
                        await HandleDogCommand();
                        break;
                    case "otter":
                        await HandleOtterCommand();
                        break;
                    case "bird":
                    case "birb":
                        await HandleBirdCommand();
                        break;
                    case "idiot":
                        await HandleIdiotCommand();
                        break;
                    case "fish":
                        await HandleFishCommand();
                        break;
                    case "lfg":
                        string game = "";
                        try
                        {
                            game = message.Content.ToLower().Split(" ")[1];
                        }
                        catch (IndexOutOfRangeException e)
                        {
                            game = "cooldowns";
                        }

                        await HandleLFGCommand(game);
                        break;
                    case "furry":
                        await HandleFurryCommand();
                        break;
                    case "gay":
                        await HandleGayCommand();
                        break;
                    case "8ball":
                        await Handle8BallCommand();
                        break;
                    case "about":
                        await HandleAboutCommand();
                        break;
                    case "aboutbutgood":
                        await HandleAboutButGoodCommand();
                        break;
                    case "pretendostatus":
                        await HandlePretendoStatusCommand();
                        break;
                    default:
                        await HandleUnknownCommand(cmd);
                        break;
                }
            }
        }


        private async Task RespondToSlashCommand(EmbedBuilder embedBuilder)
        {
            await RespondToSlashCommand(embedBuilder, null);
        }

        private async Task RespondToSlashCommand(EmbedBuilder embedBuilder, ComponentBuilder? component)
        {

            if (!modCommands.Any(_command.CommandName.Contains))
            {
                if (component == null) await _command.FollowupAsync(embed: embedBuilder.Build(), ephemeral: false);
                else await _command.FollowupAsync(embed: embedBuilder.Build(), ephemeral: false, components: component.Build());
            }
            else
            {
                if (component == null) await _command.FollowupAsync(embed: embedBuilder.Build(), ephemeral: true);
                else await _command.FollowupAsync(embed: embedBuilder.Build(), ephemeral: true, components: component.Build());

                await _modChannel.SendMessageAsync(embed: embedBuilder.Build());
            }
        }

        private async Task RespondToTextCommand(EmbedBuilder embedBuilder)
        {
            await RespondToTextCommand(embedBuilder, null);
        }

        private async Task RespondToTextCommand(EmbedBuilder embedBuilder, ComponentBuilder? component)
        {
            if (_message != null)
            {
                if (_message.Content == "?no")
                {
                    if (_userMessage.Reference != null)
                    {
                        await _userMessage.DeleteAsync();
                        await _userMessage.ReferencedMessage.ReplyAsync(embed: embedBuilder.Build());
                        return;
                    }

                    await _userMessage.DeleteAsync();
                    await _userMessage.Channel.SendMessageAsync(embed: embedBuilder.Build());
                    return;
                }

                if (!modCommands.Any(_message.Content.Contains))
                {
                    await _userMessage.ReplyAsync(embed: embedBuilder.Build());
                }
                else
                {
                    if (component == null)
                    {
                        await _modChannel.SendMessageAsync(embed: embedBuilder.Build());
                        return;
                    }

                    returnMessageID = _modChannel.SendMessageAsync(embed: embedBuilder.Build(), components: component.Build()).Result.Id;
                    await _userMessage.DeleteAsync();

                }
            }
            else
            {
                await _modChannel.SendMessageAsync(embed: embedBuilder.Build());
            }

        }


        private async Task RespondToInfoCommand(EmbedBuilder embedBuilder)
        {

            if (_userMessage.Reference != null)
            {
                await _userMessage.DeleteAsync();
                await _userMessage.ReferencedMessage.ReplyAsync(embed: embedBuilder.Build());
            }
            else
            {
                await _userMessage.ReplyAsync(embed: embedBuilder.Build());
            }
        }

        private async Task HandleMatchCommand(string game, SocketGuild guild, RestGuild restGuild)
        {
            switch (game)
            {
                case "mk7":
                    if (gamerBoard.gameMatch == null) await gamerBoard.InitMatch(game, _command);
                    else await gamerBoard.StopMatch(game, _command);
                    break;
                case "leaderboard":
                    await gamerBoard.GetLeaderboards(_command, guild, restGuild);
                    break;
                default:
                    break;
            }
        }

        readonly static string InvalidBootromParse = "Invalid error format passed!\n" +
            "A BootROM error is displayed in a bluescreen in yellow text.\n\n" +
            "Example error:\n" +
            "```\n" +
            "BOOTROM 8046\n" +
            "ERRCODE: 00F800FF\n" +
            "DEDEFFFF FFFFFFFF\n" +
            "00000000 00000000\n" +
            "```\n\n" +
            "For a short error command, please provide only the hexadecimal part of the line **ERRCODE**.\n" +
            "For a full error command, please provide the whole hexadecimal text after **ERRCODE**.\n\n" +
            "It's preferred to use the full error command.\n" +
            "The first block doesn't provide a summary for the whole code.\n" +
            "Complete details are provided with the full error.";

        private async Task HandleBootromErrorCommand(string errorparsetype, string code)
        {
            code = Data.PregeneratedRegex.Whitespaces.Replace(code, "");

            InetBot.Data.Bootrom.BootError booterror;

            bool failed = false;

            string? Description = null;
            string? SleepSwitchDescription = null;
            string? NVRAMLoadDescription = null;
            string? NTRBootLoadDescription = null;
            string? NANDLoadDescription = null;
            string[]? FirmPartitionLoadDescriptions = null;
            string[]? SDDriverDescriptions = null;
            string[]? SDHardwareDescriptions = null;

            EmbedBuilder response = new()
            {
                Title = "Bootrom Error",
                Color = 0x7f00ffu
            };

            switch (errorparsetype)
            {
                case "shortcode":
                    string matchcode = Data.PregeneratedRegex.BootromShortCodeParser.Match(code).Value;
                    if(string.IsNullOrEmpty(matchcode))
                    {
                        failed = true;
                        break;
                    }
                    uint codeint = Convert.ToUInt32(matchcode, 16);
                    booterror = new InetBot.Data.Bootrom.BootError(codeint);

                    Description = "```" +
                        "BOOTROM 8046\n" +
                        $"ERRCODE: {codeint:X8}\n" +
                        "```";

                    SleepSwitchDescription = InetBot.Data.Bootrom.BootError.TranslateSleepSwitch(booterror.SleepSwitch);
                    NVRAMLoadDescription = InetBot.Data.Bootrom.BootError.TranslateBootStatusCode(booterror.NVRAMLoadCode);
                    NTRBootLoadDescription = InetBot.Data.Bootrom.BootError.TranslateBootStatusCode(booterror.NTRBootLoadCode);
                    NANDLoadDescription = InetBot.Data.Bootrom.BootError.TranslateBootStatusCode(booterror.NANDLoadCode);

                    break;
                case "fullerror":
                    Match match = Data.PregeneratedRegex.BootromFullCodeParser.Match(code);
                    if (string.IsNullOrEmpty(match.Value))
                    {
                        failed = true;
                        break;
                    }
                    var codes = match.Groups.Values.Skip(1).Select(g => Convert.ToUInt32(g.Value, 16)).ToArray();
                    booterror = new InetBot.Data.Bootrom.BootError(codes[0], codes[1], codes[2], codes[3], codes[4]);

                    Description = "```\n" +
                        "BOOTROM 8046\n" +
                        $"ERRCODE: {codes[0]:X8}\n" +
                        $"{codes[1]:X8} {codes[2]:X8}\n" +
                        $"{codes[3]:X8} {codes[4]:X8}\n" +
                        "```";

                    SleepSwitchDescription = InetBot.Data.Bootrom.BootError.TranslateSleepSwitch(booterror.SleepSwitch);
                    NVRAMLoadDescription = InetBot.Data.Bootrom.BootError.TranslateBootStatusCode(booterror.NVRAMLoadCode);
                    NTRBootLoadDescription = InetBot.Data.Bootrom.BootError.TranslateBootStatusCode(booterror.NTRBootLoadCode);
                    NANDLoadDescription = InetBot.Data.Bootrom.BootError.TranslateBootStatusCode(booterror.NANDLoadCode);

                    FirmPartitionLoadDescriptions = booterror.FirmPartitionLoadCodes.Select(
                        g => InetBot.Data.Bootrom.BootError.TranslateBootStatusCode(g)
                    ).ToArray();

                    SDDriverDescriptions = InetBot.Data.Bootrom.BootError.TranslateSDDriverError(booterror.SDDriverError);
                    SDHardwareDescriptions = InetBot.Data.Bootrom.BootError.TranslateSDHardwareError(booterror.SDHardwareError);
                    break;
                default:
                    break;
            }

            if (failed)
            {
                response.WithDescription(InvalidBootromParse)
                    .WithColor(0xff0000u);
            }
            else
            {
                response.WithDescription(string.IsNullOrEmpty(Description) ? "Unexpected code condition" : Description);

                List<EmbedFieldBuilder> fields = new();

                if (!string.IsNullOrEmpty(SleepSwitchDescription))
                {
                    fields.Add(new EmbedFieldBuilder()
                        .WithName("Sleep Switch State")
                        .WithValue($"- {SleepSwitchDescription}")
                        .WithIsInline(false)
                    );
                }

                if (!string.IsNullOrEmpty(NVRAMLoadDescription))
                {
                    fields.Add(new EmbedFieldBuilder()
                        .WithName("NVRAM BootROM Status Code")
                        .WithValue($"- {NVRAMLoadDescription}")
                        .WithIsInline(false)
                    );
                }

                if (!string.IsNullOrEmpty(NTRBootLoadDescription))
                {
                    fields.Add(new EmbedFieldBuilder()
                        .WithName("NTRBoot BootROM Status Code")
                        .WithValue($"- {NTRBootLoadDescription}")
                        .WithIsInline(false)
                    );
                }

                if (!string.IsNullOrEmpty(NANDLoadDescription))
                {
                    fields.Add(new EmbedFieldBuilder()
                        .WithName("NAND BootROM Status Code")
                        .WithValue($"- {NANDLoadDescription}")
                    );
                }

                if (FirmPartitionLoadDescriptions != null && FirmPartitionLoadDescriptions.Length != 0)
                {
                    for (int i = 0; i < FirmPartitionLoadDescriptions.Length; i++)
                    {
                        fields.Add(new EmbedFieldBuilder()
                            .WithName($"NCSD Partition {i} BootROM Status Codes")
                            .WithValue($"- {FirmPartitionLoadDescriptions[i]}")
                            .WithIsInline(false)
                        );
                    }

                }

                if (SDDriverDescriptions != null && SDDriverDescriptions.Length != 0)
                {
                    fields.Add(new EmbedFieldBuilder()
                        .WithName("SD/MMC Driver Status Bits")
                        .WithValue(string.Join("\n", SDDriverDescriptions.Select(g => $"- {g}")))
                        .WithIsInline(false)
                    );
                }

                if (SDHardwareDescriptions != null && SDHardwareDescriptions.Length != 0)
                {
                    fields.Add(new EmbedFieldBuilder()
                        .WithName("SD/MMC Hardware Status Bits")
                        .WithValue(string.Join("\n", SDHardwareDescriptions.Select(g => $"- {g}")))
                        .WithIsInline(false)
                    );
                }

                if (fields.Count != 0) {
                    response.WithFields(fields.ToArray());
                }
            }

             await RespondToSlashCommand(response);
        }

        private async Task HandleHelpCommand(SocketGuildUser guildUser)
        {
            if (guildUser.GuildPermissions.KickMembers)
            {
                var modReplyBuilder = new EmbedBuilder()
                    .WithAuthor($"{_user.Username} [{_user.Id}]", _user.GetAvatarUrl() ?? _user.GetDefaultAvatarUrl())
                    .WithTitle("Inet-Kun Moderator Help")
                    .WithDescription("**Inet is your Moderation and Modmail bot for the r/3DS Discord!**\n" +
                    "Here is an overview of the commands with examples! The '?' commands work the same way.\n" +
                    "__**Applying punishments**__\n" +
                    "`/warn <@user> <reason>`\n" +
                    "'/warn <@177732626424135680> Sending a risque meme.'\n" +
                    "Warns the specified user.\n\n" +
                    "`/mute <@user> <duration> <reason>`\n" +
                    "'/mute <@177732626424135680> 10m Spamming furry memes.'\n" +
                    "'/mute <@177732626424135680> 2h He just keeps spamming em.'\n" +
                    "'/mute <@177732626424135680> 7d I have had enough.'\n" +
                    "Times out the specified user for a specified duration. Durations are combineable.\n\n" +
                    "`/nohelp <@user>`\n" +
                    "'/nohelp <@177732626424135680>'\n" +
                    "Nohelps the specified user, removing their ability to talk in <#269822066474090497> and <#1019955967410065418>.\n\n" +
                    "`/kick <@user> <reason>`\n" +
                    "'/kick <@177732626424135680> Didnt post a daily otter picture.'\n" +
                    "Kicks the specified user.\n\n" +
                    "`/ban <@user> <reason>`\n" +
                    "'/ban <@177732626424135680> Said he would never post otters again.'\n" +
                    "Bans the specified user.\n\n" +
                    "You can undo all punishments with `unwarn`, `unmute`, `yeshelp`, `unkick` and `unban`. unwarn and unkick will just disable the punishments for the user.\n\n" +
                    "__**Looking up punishments**__\n" +
                    "In case you want to look up past punishments, you can do so by the punishment ID, the executing moderator or the target user.\n" +
                    "`/getpunishments <id/mod/target> <id/@user>`\n" +
                    "'/getpunishments id 17'\n" +
                    "'/getpunishments moderator <@177732626424135680>'\n" +
                    "'/getpunishments target <@177732626424135680>'\n\n" +
                    "`/prune channel <#message> <amount>`\n" +
                    "'/prune channel <#248506824129642503> 10'\n" +
                    "Prune a specified number of messages from a channel.");

                if (isSlashCommand) await RespondToSlashCommand(modReplyBuilder);
                else await RespondToTextCommand(modReplyBuilder);
            }

            var userReplyBuilder = new EmbedBuilder()
                .WithAuthor($"{_user.Username} [{_user.Id}]", _user.GetAvatarUrl() ?? _user.GetDefaultAvatarUrl())
                .WithTitle("Inet-Kun User Help")
                .WithDescription("**Inet is your Fun and Modmail bot for the r/3DS Discord!**\n" +
                "Here is an overview of the commands with examples!\n\n" +
                "`?otter/dog/cat/bird`\n" +
                "Gets a random image of your favourite critter.\n\n" +
                "`?format/piracy/panel/fileextension/pretendo/citra/n3ds/n2dsxl`\n" +
                "Provides information about various topics.\n\n" +
                "`?sd <transfer>`\n" +
                "Gives you information about SD cards and optionally how to transfer your data to a new card.\n\n" +
                "`/bootromerror <shortcode/fullerror> <error code>`\n" +
                "'/bootromerror shortcode error: 00F800FF'\n" +
                "'/bootromerror fullerror error: 00F800FF CFCFFFFF FFFFFFFF 00000000 00000000'\n" +
                "Breaks down a bootrom error message.\n\n" +
                "`?guide <transfer, cfwupdate, systemupdate, regionchange>`\n" +
                "Gives you information about guides. Optionally points you to guide sections.\n\n" +
                "`?links`\n" +
                "Gives you a list of useful links.\n\n" +
                "`?model`\n" +
                "Gives you a list of pros and cons for each 3DS model.\n\n" +
                "`?lfg pokemon/mk7/smash/luigi/triforce/animal crossing`\n" +
                "Ping the role for each game with a 24 hour cooldown.\n\n" +
                "`/match mk7/leaderboard`\n" +
                "Start a match of Mario Kart 7 or look at the current leaderboard.(Slash only)\n\n" +
                "`?rule <1-10>`\n" +
                "Shows you the specified rule.\n\n" +
                "`?ping`\n" +
                "Get the bots ping to discord.\n\n" +
                "`?about`\n" +
                "Shows some information about the bot.");

            if (isSlashCommand) await RespondToSlashCommand(userReplyBuilder);
            else await RespondToTextCommand(userReplyBuilder);
        }

        private async Task HandleRulesCommand(int rule, long bet, SocketGuildUser guildUser)
        {
            string title = "Oops!";
            string description = "Something went wrong!";
            Color color = Color.DarkerGrey;
            string url = "";

            string[] strings = { "", "", "", "" };

            bool isNegative = false;

            if (rule < 0)
            {
                isNegative = true;
                rule = -rule;
            }

            switch (rule)
            {
                //9
                case 0:
                    title = "‎ ";
                    description = "";
                    color = Color.Parse("#000000");
                    break;
                case 1:
                    title = "Rule 1: Be nice";
                    description = "Treat all users in the server with respect and kindness. Everyone is entitled to disagree and have their own opinions, " +
                        "but do so in a civil and clean way. Remember, there is an actual person on the other side of the screen.";
                    color = Color.Green;
                    break;
                case 2:
                    title = "Rule 2: No spamming";
                    description = "No spamming or trolling. This includes, but is not limited to: AI generated content, excessive bot commands, pings, images, and links to other websites. " +
                        "It's completely unnecessary and just clogs and disrupts the chat.";
                    color = Color.Orange;
                    break;
                case 3:
                    title = "Rule 3: No Trading";
                    description = "Trading, begging, or selling of any kind is not allowed. We have no way of keeping track of any kinds of transactions of this nature, " +
                        "nor are we responsible for any missing or lost packages. Take things like this to the appropriate sub on reddit.";
                    color = Color.LightOrange;
                    break;
                case 4:
                    title = "Rule 4: SFW only";
                    description = "NSFW content is not allowed. This should go without saying. We are a server and subreddit consisting of people of all ages. " +
                        "No one wants to see something inappropriate. Take all of that content far away from here.";
                    color = Color.Red;
                    break;
                case 5:
                    title = "Rule 5: No self-promotion";
                    description = "Self-promotion/advertising, links to other Discord servers, or affiliate links are not permitted. Content in chat should keep users engaged and relevant " +
                        "to the topic at hand, not stray away from it.";
                    color = Color.Magenta;
                    break;
                case 6:
                    title = "Rule 6: No spoilers";
                    description = "No spoilers.Just don't do it. Some people don't like being spoiled or just aren't up to date with the latest news. " +
                        "If there is something you are itching to get out, at least start your message with a spoiler warning or take it to PM.";
                    color = Color.Teal;
                    break;
                case 7:
                    title = "Rule 7: No piracy";
                    description = "While homebrew and flashcart discussion is allowed, talk about piracy or links that redirect to ROM/emulator download sites is strictly prohibited. " +
                        "It's illegal and can lead to all sorts of trouble, simple as that.";
                    color = Color.DarkGrey;
                    break;
                case 8:
                    title = "Rule 8: Stay on topic";
                    description = "Use the appropriate channel. The server is made for ease of use and for everyone to enjoy and their experience on Discord. " +
                        "Use it correctly and to your advantage. It helps keeps the server clean and organized.";
                    color = Color.Purple;
                    break;
                case 9:
                    title = "Rule 9: Keep it to English";
                    description = "Please keep the language in the server to English. It makes discussion and support more fluid and accessible to more people. " +
                        "Feel free to use a translator if you can't communicate otherwise.";
                    color = Color.DarkPurple;
                    break;
                case 10:
                    title = "Rule 10: Obey the mods";
                    description = "Obey mods at all times. If a mod tells you something, it's in your best interest to listen to them. " +
                        "We are always here to help keep the server running and in good shape in conjunction with the subreddit.";
                    color = Color.DarkMagenta;
                    break;
                case 11:
                    title = "Rule 11: Have fun!";
                    description = "Do not break this one.";
                    color = Color.Blue;
                    break;
                case 12:
                    title = "Rule 12: There is no rule 12";
                    description = "Go away.";
                    color = Color.Parse("#ff00ff");
                    break;
                case 34:
                    title = "Rule 34: If it exists, it's not on this server";
                    description = "Don't mind D3R-BOT...";
                    color = Color.Parse("#aae5a4");
                    break;
                case 42:
                    title = "Rule 42: The answer";
                    description = "To life, the universe, and everything.";
                    color = Color.Parse("#000000");
                    break;
                case 69:
                    title = "Rule 69: Nice.";
                    description = "Nice.";
                    color = Color.Parse("#922B3E");
                    break;
                case 404:
                    title = "Rule 404: Not found";
                    description = "";
                    color = Color.Red;
                    break;
                case 418:
                    title = "Rule 418: I'm a teapot";
                    description = "I cannot brew coffee.";
                    color = Color.DarkGreen;
                    break;
                case 420:
                    title = "Rule 420: Nice.";
                    description = "Nice.";
                    color = Color.Parse("#A2231D");
                    break;
                case 621:
                    title = "Rule 621: Why did you type this";
                    description = "Rules of furry convention hygene:\n6 hours of sleep per night.\n2 meals per day.\n1 shower per day.\n";
                    color = Color.Parse("#012e56");
                    break;
                case 777:
                    title = "Rule 777: 90% of gambling addicts quit right before their big hit.";
                    strings = gambling(guildUser, bet).Result;
                    description = $"\n-# >Inet's Casino<\n" +
                        $"───────────\n" +
                        $"| {strings[0]} | {strings[1]} | {strings[2]} |\n" +
                        $"───────────\n\n" +
                        $"{strings[3]}";
                    color = Color.Gold;
                    break;
                case 1010:
                    title = "Rule 1010: SpyderDK";
                    description = "Vendell's bf :3";
                    color = Color.Parse("#ffe554");
                    break;
                case 1337:
                    title = "Rul3 1337: l33t h4xx0r";
                    description = "im in.";
                    color = Color.Parse("#00ff00");
                    break;
                case 0403:
                    title = "Rule 0403: Wario always wins! Wahaha!";
                    description = "";
                    color = Color.DarkPurple;
                    url = "https://cdn.discordapp.com/attachments/1243605737826160670/1406873568410603620/IMG_1262.jpg";
                    break;
                case 0902:
                    title = "Rule 0902: Own a Wii U";
                    description = "Just buy one bro.";
                    color = Color.Parse("#14b7fc");
                    break;
                case 0909:
                    title = "Rule 0909: 宇宙機長 ジース";
                    description = "AKA.:\n" +
                        "Goku mod guy, Goku guy, Smiley, Jiece, Space, Space Captain, Japanese guy, Chinese Goku guy, Chinese character guy, Chinese goku letters guy, " +
                        "Japanese Goku guy, Japanese symbols guy, Goku, Chinese Goku, Chinese anime guy, Scj, chinese goku mod anime guy, Japanese person, Spacecaptainfurry, Goku Japanese person, " +
                        "Furry goku man, Soace Captain Jeice, Lord Jeice, Space Furry Jeice, japanese/british man, yuG ukoG esenapaJ, closet furry mod, chinese letters mod anime guy, Goku man, furryku, Chef, " +
                        "Juice, Furry boy, Japanese boy, Soace, Furry japanese goku mod, Chinese letter guy, Charger boy, Space Cat Jeice, jeissolini, furjeice, ginyu's red fella, Japanese goku guy, " +
                        "Chinese Goku Mod Anime Furry Guy, Furry man, British Boy, Furry british chinese goku, Goku pfp, Mec Goku chinois Modérateur d'Anime Furry, Chinese Goku Furry Mod Guy, Arabic Goku, " +
                        "Jeicd, Keice, japanese furry, British Goku, Mr Furry, Jeicey boy, British juice, Juice box, Sensei, Funny hair furry anime man, Cheese, Space Captain Cheese, " +
                        "The mod with the goku pfp and the jaonese name, Arabic Goku, chinese goku mod anime guy god, Chinese gok san, that dbz mod, Jeicenet, ケモナー検討者, Chief";
                    color = Color.Orange;
                    break;
                case 8008:
                case 5318008:
                    title = $"Rule {rule}: Tits!";
                    description = "Have some great tits";
                    color = Color.Blue;
                    url = "https://www.ivelvalleybirdfood.co.uk/media/blog/blog-cover-Bird-Guide-British-Tit-Family.webp";
                    break;
                case 1000:
                    title = "**Rules of the r/3DS Discord server**";
                    description = "Rule 1: Be kind\n" +
                        "Rule 2: No Spamming\n" +
                        "Rule 3: No Trading\n" +
                        "Rule 4: SFW only\n" +
                        "Rule 5: No self-promotion\n" +
                        "Rule 6: No Spoliers\n" +
                        "Rule 7: No piracy\n" +
                        "Rule 8: Stay on topic\n" +
                        "Rule 9: Keep it to english\n" +
                        "Rule 10: Obey the mods\n" +
                        "Rule 11: Have fun!\n\n" +
                        "By joining and participating in the server you agree to oblige to all the above rules.";
                    break;
                default:
                    title = "Rule does not exist";
                    description = "Please find a rule that does.";
                    break;
            }

            if (isNegative)
            {
                title = new string(title.ToCharArray().Reverse().ToArray());
                description = new string(description.ToCharArray().Reverse().ToArray());

                if (rule == 8008 || rule == 5318008)
                {
                    url = "https://files.vendell.online/blog-cover-Bird-Guide-British-Tit-Family.webp";
                }
            }

            if (strings[3].StartsWith("[Sorry Link"))
            {
                url = "https://files.vendell.online/morshu-legend-of-zelda.gif";
            }

            var replyBuilder = new EmbedBuilder()
                .WithTitle(title)
                .WithColor(color)
                .WithDescription(description)
                .WithImageUrl(url);

            await RespondToInfoCommand(replyBuilder);
        }

        private async Task HandleBalanceCommand()
        {
            UserFileRoot userFileRoot = UserFileRoot.GetUsers();
            List<User> userList = userFileRoot.userList;

            User currentUser = null;

            var userEmbed = new EmbedBuilder()
                .WithAuthor($"{_user.Username} [{_user.Id}]", _user.GetAvatarUrl() ?? _user.GetDefaultAvatarUrl())
                .WithTitle($":bank: Your current balance:")
                .WithFooter("Gamble responsibly. Please.")
                .WithColor(Color.Green);

            List<User> sortedCoins = userList.OrderByDescending(x => x.coins).ToList();
            List<User> sortedKappas = userList.OrderByDescending(x => x.kappas).ToList();
            List<User> sortedCredits = userList.OrderByDescending(x => x.credits).ToList();

            foreach (var item in userList)
            {
                if (item.Id == _user.Id)
                {
                    currentUser = item;
                    userEmbed.Description = $"Coins: **{item.coins:n0}**:coin: ({sortedCoins.IndexOf(item) + 1})\n" +
                        $"Kappas: **{item.kappas:n0}**<:kappa:267359233618477057> ({sortedKappas.IndexOf(item) + 1})\n" +
                        $"Social Credits: **{item.credits:n0}**<:nookstare:756565740022267946> ({sortedCredits.IndexOf(item) + 1})\n";
                }
            }
            if (currentUser == null) userEmbed.Description = "You currently do not have a balance! Please gamble first.";

            if (isSlashCommand) await RespondToSlashCommand(userEmbed);
            else await RespondToTextCommand(userEmbed);

        }

        private async Task HandleLeaderboardCommand()
        {
            UserFileRoot userFileRoot = UserFileRoot.GetUsers();
            List<User> userList = userFileRoot.userList;

            var userEmbed = new EmbedBuilder()
                .WithAuthor($"{_guild.Name} [{_guild.Id}]", _guild.IconUrl)
                .WithTitle($":bank: The Current gambling leaderboards:")
                .WithFooter("Gamble responsibly. Please.")
                .WithColor(Color.Green);

            List<User> sortedList = userList.OrderByDescending(x => x.coins).ToList();

            string coinlist = "";
            for (int i = 0; i < 5; i++) coinlist = coinlist + $"**{i + 1}) {_guild.GetUser(sortedList.ElementAt(i).Id).Username}**: {sortedList.ElementAt(i).coins:n0}:coin:\n";
            userEmbed.AddField(":coin: Coins", coinlist + "\n", false);

            sortedList = userList.OrderByDescending(x => x.kappas).ToList();
            string kappalist = "";
            for (int i = 0; i < 5; i++) kappalist = kappalist + $"**{i + 1}) {_guild.GetUser(sortedList.ElementAt(i).Id).Username}**: {sortedList.ElementAt(i).kappas:n0}<:kappa:267359233618477057>\n";
            userEmbed.AddField("<:kappa:267359233618477057> Kappas", kappalist + "\n", false);

            sortedList = userList.OrderByDescending(x => x.credits).ToList();
            string creditlist = "";
            for (int i = 0; i < 5; i++) creditlist = creditlist + $"** {i + 1} ) {_guild.GetUser(sortedList.ElementAt(i).Id).Username}**: {sortedList.ElementAt(i).credits:n0}<:nookstare:756565740022267946>\n";
            userEmbed.AddField("<:nookstare:756565740022267946> Social Credits", creditlist + "\n", false);

            if (isSlashCommand) await RespondToSlashCommand(userEmbed);
            else await RespondToTextCommand(userEmbed);

        }

        private async Task<string[]> gambling(SocketGuildUser guildUser, long bet)
        {
            UserFileRoot userFileRoot = UserFileRoot.GetUsers();
            List<User> userList = userFileRoot.userList;

            User currentUser = null;

            long winnings;

            bool userExists;
            bool userIsPoor = false;

            foreach (var user in userList)
            {
                if (user.Id == _user.Id)
                {
                    currentUser = user;
                }
            }
            if (currentUser == null)
            {
                currentUser = new User();
                currentUser.Id = _user.Id;
                currentUser.coins = 1000;
                currentUser.kappas = 0;
                currentUser.credits = 0;
            }

            string[] returns = ["", "", "", "Sorry! You win nothing!"];
            string[] symbols = ["🍒", "<:blue3ds:278714406047711232>", "<:switch:740276984810176614>", "<:mk7:777575859229949962>", "<:white3ds:278714365597974538>", "<:pokeball:756565740106285126>", "<:otterthink:1025026234897420299>", ":lemon:", "<:taiyaki:741002591030476874>"]; //9
            int num1, num2, num3;

            Random rand = new Random();

            num1 = rand.Next(symbols.Length);
            num2 = rand.Next(symbols.Length);
            num3 = rand.Next(symbols.Length);

            returns[0] = symbols[num1];
            returns[1] = symbols[num2];
            returns[2] = symbols[num3];

            if (currentUser.coins < 0 && bet != 0)
            {
                returns[0] = ":x:";
                returns[1] = ":x:";
                returns[2] = ":x:";
                returns[3] = $"[Sorry Link, I can't give credit. Come back when you're a little MMMMMMMMMMMMM richer!](https://www.youtube.com/watch?v=J8XxuW-Orww&t=13s)\n" +
                    $"You currently have **{currentUser.coins:n0}**:coin:\nThe bank decided that you are a really bad gambler and will no longer " +
                    $"grant you any loans. Please contact <@177732626424135680> and beg for mercy.";

                userExists = false;

                foreach (var item in userList)
                {
                    if (item.Id == currentUser.Id)
                    {
                        item.coins = currentUser.coins;
                        item.credits = currentUser.credits;
                        item.kappas = currentUser.kappas;
                        userExists = true;
                    }
                }

                if (!userExists) userList.Add(currentUser);

                await SaveUser(userFileRoot);

                return returns;

            }

            if (bet > currentUser.coins && (currentUser.coins >= 1000 || bet > 1000) && bet != 0)
            {
                returns[0] = ":x:";
                returns[1] = ":x:";
                returns[2] = ":x:";
                returns[3] = $"[Sorry Link, I can't give credit. Come back when you're a little MMMMMMMMMMMMM richer!](https://www.youtube.com/watch?v=J8XxuW-Orww&t=13s)\nYou currently have **{currentUser.coins:n0}**:coin:";

                userExists = false;

                foreach (var item in userList)
                {
                    if (item.Id == currentUser.Id)
                    {
                        item.coins = currentUser.coins;
                        item.credits = currentUser.credits;
                        item.kappas = currentUser.kappas;
                        userExists = true;
                    }
                }

                if (!userExists) userList.Add(currentUser);

                await SaveUser(userFileRoot);

                return returns;
            }
            else if (bet > currentUser.coins && currentUser.coins < 1000 && bet <= 1000 && bet != 0)
            {
                currentUser.coins = bet;
                userIsPoor = true;
            }

            if (bet < 0)
            {
                returns[0] = ":x:";
                returns[1] = ":x:";
                returns[2] = ":x:";
                returns[3] = $"Sorry! You cannot bet negative coins.";

                userExists = false;

                foreach (var item in userList)
                {
                    if (item.Id == currentUser.Id)
                    {
                        item.coins = currentUser.coins;
                        item.credits = currentUser.credits;
                        item.kappas = currentUser.kappas;
                        userExists = true;
                    }
                }

                if (!userExists) userList.Add(currentUser);

                await SaveUser(userFileRoot);

                return returns;
            }

            if (num1 == num2 && num1 == num3 && num2 == num3)
            {
                switch (num1)
                {
                    case 0:
                        winnings = bet * 112 / 10;
                        returns[3] = $"Congratulations! You win {winnings:n0}:coin:!";
                        currentUser.coins = currentUser.coins + winnings;
                        break;
                    case 1:
                        winnings = bet / 20;
                        returns[3] = $"Congratulations! You win {winnings:n0}<:nookstare:756565740022267946>!";
                        currentUser.credits = currentUser.credits + winnings;
                        break;
                    case 2:
                        winnings = bet * 60;
                        returns[3] = $"Congratulations! You win {winnings:n0}:coin: and a warn!";
                        await HandleWarnCommand(guildUser, "Won too hard at the Inet casino.", _guild);
                        currentUser.coins = currentUser.coins + winnings;
                        break;
                    case 3:
                        //1425224385467388014
                        winnings = bet * 100;
                        returns[3] = $"Congratulations! You win {winnings:n0}:coin: and a useless role!!";
                        await guildUser.AddRoleAsync(1425224385467388014);
                        currentUser.coins = currentUser.coins + winnings;
                        break;
                    case 4:
                        winnings = bet * 50;
                        returns[3] = $"Congratulations! You win {winnings:n0}:coin:!";
                        currentUser.coins = currentUser.coins + winnings;
                        break;
                    case 5:
                        winnings = bet * 70;
                        returns[3] = $"Congratulations! You win {winnings:n0}:coin:!";
                        currentUser.coins = currentUser.coins + winnings;
                        break;
                    case 6:
                        winnings = bet * 20;
                        returns[3] = $"Congratulations! You win {winnings:n0}<:kappa:267359233618477057>!";
                        currentUser.kappas = currentUser.kappas + winnings;
                        break;
                    case 7:
                        winnings = bet * 80;
                        returns[3] = $"Congratulations! You win {winnings:n0}:coin:!";
                        currentUser.coins = currentUser.coins + winnings;
                        break;
                    case 8:
                        winnings = bet * 90;
                        returns[3] = $"Congratulations! You win {winnings:n0}:coin:!";
                        currentUser.coins = currentUser.coins + winnings;
                        break;

                }
            }
            else if (num1 == num2 || num2 == num3)
            {
                int winner = 0;
                if (num1 == num2) winner = num1;
                if (num2 == num3) winner = num2;

                switch (winner)
                {
                    case 0:
                        winnings = bet * 2;
                        returns[3] = $"Congratulations! You win {winnings:n0}:coin:!";
                        currentUser.coins = currentUser.coins + winnings;

                        break;
                    case 1:
                        winnings = bet * 175 / 100;
                        returns[3] = $"Congratulations! You win {winnings:n0}:coin:!";
                        currentUser.coins = currentUser.coins + winnings;

                        break;
                    case 2:
                        winnings = bet * 150 / 100;
                        returns[3] = $"Congratulations! You win {winnings:n0}:coin:!";
                        currentUser.coins = currentUser.coins + winnings;

                        break;
                    case 3:
                        winnings = bet * 5;
                        returns[3] = $"Congratulations! You lose {winnings:n0}:coin:!";
                        currentUser.coins = currentUser.coins - winnings;

                        break;
                    case 4:
                        winnings = bet * 120 / 100;
                        returns[3] = $"Congratulations! You win {winnings:n0}:coin:!";
                        currentUser.coins = currentUser.coins + winnings;

                        break;
                    case 5:
                        winnings = bet;
                        returns[3] = "Congratulations! You broke even!";
                        currentUser.coins = currentUser.coins + winnings;
                        break;
                    case 6:
                        winnings = bet * 75 / 100;
                        returns[3] = $"Congratulations! You win {winnings:n0}<:kappa:267359233618477057>!";
                        currentUser.kappas = currentUser.kappas + winnings;

                        break;
                    case 7:
                        winnings = bet * 75 / 100;
                        returns[3] = $"Congratulations! You win {winnings:n0}<:nookstare:756565740022267946>!";
                        currentUser.credits = currentUser.credits + winnings;
                        break;
                    case 8:
                        winnings = bet * 110 / 100;
                        returns[3] = $"Congratulations! You win {winnings:n0}:coin:!";
                        currentUser.coins = currentUser.coins + winnings;

                        break;
                }
            }

            if (userIsPoor) returns[3] += $" You didn't have enough money to complete the bet. So the bank gave you a loan. ";
            returns[3] += $" You bet {bet:n0}:coin:";

            userExists = false;

            foreach (var item in userList)
            {
                if (item.Id == currentUser.Id)
                {
                    item.coins = currentUser.coins - bet;
                    item.credits = currentUser.credits;
                    item.kappas = currentUser.kappas;
                    userExists = true;
                }
            }

            if (!userExists) userList.Add(currentUser);

            await SaveUser(userFileRoot);

            return returns;
        }

        public async Task HandleBanCommand(SocketGuildUser guildUser, string reason, SocketGuild guild)
        {
            if (guildUser.GuildPermissions.KickMembers)
            {
                EmbedBuilder staffMemberPunish = new EmbedBuilder()
                    .WithAuthor($"{_user.Username} [{_user.Id}]", _user.GetAvatarUrl() ?? _user.GetDefaultAvatarUrl())
                    .WithTitle("__I can't do that!__")
                    .WithDescription($"You can't ban other staff members.")
                    .WithColor(Color.Red);

                if (isSlashCommand) await RespondToSlashCommand(staffMemberPunish);
                else await RespondToTextCommand(staffMemberPunish);

                return;
            }

            //Create Punishment in DB and save
            PunishmentFileRoot punishments = PunishmentFileRoot.GetPunishments();
            punishments.punishmentIndex++;

            Punishment punishment = new();
            punishment.targetID = guildUser.Id;
            punishment.type = Punishment.Type.BAN;
            punishment.reason = reason;
            punishment.duration = "N/A";
            punishment.modID = _user.Id;
            punishment.punishmentID = punishments.punishmentIndex;
            punishment.timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            punishment.active = true;
            punishment.notifMsgID = 0;

            //Create Mod Log
            var responseBuilder = new EmbedBuilder()
                .WithAuthor($"{_user.Username} [{_user.Id}]", _user.GetAvatarUrl() ?? _user.GetDefaultAvatarUrl())
                .WithTitle("__Ban applied successfully__")
                .WithDescription($":white_check_mark: `{guildUser.Username}` [{guildUser.Id}] has been banned for __{reason}__. #{punishment.punishmentID}")
                .WithColor(Color.Red)
                .WithCurrentTimestamp();

            //Create User DM
            var warnBuilder = new EmbedBuilder()
                .WithAuthor($"{guild.Name} [{guild.Id}]", guild.IconUrl)
                .WithTitle("**__Ooops...It looks like you have broken the rules of the server.__**")
                .WithDescription($"You have been banned for __{reason}__.")
                .AddField("Punishment ID", $"#{punishment.punishmentID}", true)
                .AddField("Punishent Type", "BAN", true)
                .AddField("Note", "If you disagree with the action taken, please visit [this link](https://forms.gle/CMm8jPAxQCSoGYVY8)\n" +
                "The Google Form above is the **ONLY** way to appeal. We will **NEVER** direct message you about any actions taken.", false)
                .WithColor(Color.LightOrange)
                .WithImageUrl("https://cdn.discordapp.com/attachments/971110878638407764/1244388234981670995/lightOrange.jpg")
                .WithFooter("By joining /r/3DS, you agree that you have read our rules and that you will follow them.\r\nHowever, you have not, and this has led to a punishment.");

            //Send both

            try
            {
                punishment.notifMsgID = guildUser.SendMessageAsync(embed: warnBuilder.Build()).Result.Id;
            }
            catch (AggregateException e)
            {
                e.Handle((x) =>
                {
                    if (x is HttpException && ((HttpException)x).DiscordCode == DiscordErrorCode.CannotSendMessageToUser)
                    {
                        responseBuilder.AddField("Note!", "I couldn't send the user a DM. They will not receive the notification and won't be able to appeal.");
                        return true;
                    }

                    return false;
                });
            }

            if (isSlashCommand) await RespondToSlashCommand(responseBuilder);
            else await RespondToTextCommand(responseBuilder);

            punishments.punishmentList.Add(punishment);

            await SavePunishment(punishments);

            await guildUser.BanAsync(0, $"{reason} #{punishment.punishmentID}");
        }

        private async Task HandleUnbanCommand(ulong guildUserId, SocketGuild guild, DiscordSocketClient client)
        {
            var user = client.GetUserAsync(guildUserId).Result;

            try
            {
                await guild.RemoveBanAsync(guildUserId);
            }
            catch (HttpException e)
            {
                if (e.DiscordCode == DiscordErrorCode.UnknownBan)
                {
                    var notbannedBuilder = new EmbedBuilder()
                        .WithAuthor($"{_user.Username} [{_user.Id}]", _user.GetAvatarUrl() ?? _user.GetDefaultAvatarUrl())
                        .WithTitle("__User not banned!__")
                        .WithDescription($":x: `{user.Username}` [{user.Id}] is not banned or I couldn't find their ban.")
                        .WithColor(Color.Green)
                        .WithCurrentTimestamp();

                    if (isSlashCommand) await RespondToSlashCommand(notbannedBuilder);
                    else await RespondToTextCommand(notbannedBuilder);

                    return;
                }
            }

            PunishmentFileRoot punishments = PunishmentFileRoot.GetPunishments();
            List<Punishment> reversedPunishments = new();

            foreach (var item in punishments.punishmentList)
            {
                reversedPunishments.Add(item);
            }
            reversedPunishments.Reverse();

            foreach (var reversedItem in reversedPunishments)
            {
                if (reversedItem.targetID == guildUserId && reversedItem.type == Punishment.Type.BAN && reversedItem.active)
                {
                    foreach (var item in punishments.punishmentList)
                    {
                        if (item.punishmentID == reversedItem.punishmentID)
                        {
                            var responseBuilder = new EmbedBuilder()
                                .WithAuthor($"{_user.Username} [{_user.Id}]", _user.GetAvatarUrl() ?? _user.GetDefaultAvatarUrl())
                                .WithTitle("__Unban applied successfully__")
                                .WithDescription($":white_check_mark: `{user.Username}` [{user.Id}] has been unbanned, their punishment **#{item.punishmentID}** has been set to inactive.")
                                .WithColor(Color.Green)
                                .WithCurrentTimestamp();

                            var notifBuilder = new EmbedBuilder()
                                .WithAuthor($"{guild.Name} [{guild.Id}]", guild.IconUrl)
                                .WithTitle("__You have been unbanned")
                                .WithDescription($"Your ban **#{item.punishmentID}** with reason `{item.reason}` has been set to inactive.")
                                .WithColor(Color.Green)
                                .WithCurrentTimestamp();

                            try
                            {
                                await user.SendMessageAsync(embed: notifBuilder.Build());
                            }
                            catch (AggregateException e)
                            {
                                e.Handle((x) =>
                                {
                                    if (x is HttpException && ((HttpException)x).DiscordCode == DiscordErrorCode.CannotSendMessagesToThisUserDueToHavingNoMutualGuilds)
                                    {
                                        responseBuilder.AddField("Note!", "I couldn't send the user a DM. They will not receive the notification.");
                                        return true;
                                    }

                                    return false;
                                });
                            }


                            if (isSlashCommand) await RespondToSlashCommand(responseBuilder);
                            else await RespondToTextCommand(responseBuilder);

                            item.active = false;
                            await SavePunishment(punishments);
                            break;
                        }
                    }
                }
            }
        }

        private async Task HandleKickCommand(SocketGuildUser guildUser, string reason, SocketGuild guild)
        {
            if (guildUser.GuildPermissions.KickMembers)
            {
                EmbedBuilder staffMemberPunish = new EmbedBuilder()
                    .WithAuthor($"{_user.Username} [{_user.Id}]", _user.GetAvatarUrl() ?? _user.GetDefaultAvatarUrl())
                    .WithTitle("__I can't do that!__")
                    .WithDescription($"You can't kick other staff members.")
                    .WithColor(Color.Red);

                if (isSlashCommand) await RespondToSlashCommand(staffMemberPunish);
                else await RespondToTextCommand(staffMemberPunish);

                return;
            }

            //Create Punishment in DB
            PunishmentFileRoot punishments = PunishmentFileRoot.GetPunishments();
            punishments.punishmentIndex++;

            Punishment punishment = new();
            punishment.targetID = guildUser.Id;
            punishment.type = Punishment.Type.KICK;
            punishment.reason = reason;
            punishment.duration = "N/A";
            punishment.modID = _user.Id;
            punishment.punishmentID = punishments.punishmentIndex;
            punishment.timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            punishment.active = true;

            var responseBuilder = new EmbedBuilder()
                .WithAuthor($"{_user.Username} [{_user.Id}]", _user.GetAvatarUrl() ?? _user.GetDefaultAvatarUrl())
                .WithTitle("__Kick applied successfully__")
                .WithDescription($":white_check_mark: `{guildUser.Username}` [{guildUser.Id}] has been kicked for __{reason}__. #{punishment.punishmentID}")
                .WithColor(Color.Orange)
                .WithCurrentTimestamp();

            //Create User DM
            var warnBuilder = new EmbedBuilder()
                .WithAuthor($"{guild.Name} [{guild.Id}]", guild.IconUrl)
                .WithTitle("**__Ooops...It looks like you have broken the rules of the server.__**")
                .WithDescription($"You have been kicked for __{reason}__.")
                .AddField("Punishment ID", $"#{punishment.punishmentID}", true)
                .AddField("Punishent Type", "KICK", true)
                .AddField("Note", "If you disagree with the action taken, please reply to this message to open a ModMail ticket.", false)
                .WithColor(Color.LightOrange)
                .WithImageUrl("https://cdn.discordapp.com/attachments/971110878638407764/1244388234981670995/lightOrange.jpg")
                .WithFooter("By joining /r/3DS, you agree that you have read our rules and that you will follow them.\r\nHowever, you have not, and this has led to a punishment.");

            //Send both and save notification message ID

            try
            {
                punishment.notifMsgID = guildUser.SendMessageAsync(embed: warnBuilder.Build()).Result.Id;
            }
            catch (AggregateException e)
            {
                e.Handle((x) =>
                {
                    if (x is HttpException && ((HttpException)x).DiscordCode == DiscordErrorCode.CannotSendMessageToUser)
                    {
                        responseBuilder.AddField("Note!", "I couldn't send the user a DM. They will not receive the notification and won't be able to open a modmail.");
                        return true;
                    }

                    return false;
                });
            }

            if (isSlashCommand) await RespondToSlashCommand(responseBuilder);
            else await RespondToTextCommand(responseBuilder);

            //save punishment in DB
            punishments.punishmentList.Add(punishment);

            await SavePunishment(punishments);

            await guildUser.KickAsync($"{reason} #{punishment.punishmentID}");
        }

        private async Task HandleUnkickCommand(SocketGuildUser? guildUser, string by, string? valueID, SocketGuild guild)
        {
            PunishmentFileRoot punishments = PunishmentFileRoot.GetPunishments();
            List<Punishment> reversedPunishments = new();

            foreach (var item in punishments.punishmentList)
            {
                reversedPunishments.Add(item);
            }
            reversedPunishments.Reverse();

            switch (by)
            {
                case "id":

                    foreach (var item in punishments.punishmentList)
                    {
                        if (item.punishmentID == ulong.Parse(valueID))
                        {
                            var user = guild.GetUser(item.targetID);

                            var responseBuilder = new EmbedBuilder()
                                .WithAuthor($"{_user.Username} [{_user.Id}]", _user.GetAvatarUrl() ?? _user.GetDefaultAvatarUrl())
                                .WithTitle("__Unkick applied successfully__")
                                .WithDescription($":white_check_mark: `{user.Username}` [{user.Id}] has been unkicked, their punishment **#{item.punishmentID}** has been set to inactive.")
                                .WithColor(Color.Green)
                                .WithCurrentTimestamp();

                            var notifBuilder = new EmbedBuilder()
                                .WithAuthor($"{guild.Name} [{guild.Id}]", guild.IconUrl)
                                .WithTitle("__You have been unkicked__")
                                .WithDescription($"Your kick **#{item.punishmentID}** with reason `{item.reason}` has been set to inactive.")
                                .WithColor(Color.Green)
                                .WithCurrentTimestamp();

                            try
                            {
                                await user.SendMessageAsync(embed: notifBuilder.Build());
                            }
                            catch (AggregateException e)
                            {
                                e.Handle((x) =>
                                {
                                    if (x is HttpException && ((HttpException)x).DiscordCode == DiscordErrorCode.CannotSendMessageToUser)
                                    {
                                        responseBuilder.AddField("Note!", "I couldn't send the user a DM. They will not receive the notification.");
                                        return true;
                                    }

                                    return false;
                                });
                            }

                            if (isSlashCommand) await RespondToSlashCommand(responseBuilder);
                            else await RespondToTextCommand(responseBuilder);

                            item.active = false;
                            await SavePunishment(punishments);
                            break;
                        }
                    }
                    break;
                case "user":

                    foreach (var reversedItem in reversedPunishments)
                    {
                        if (reversedItem.targetID == guildUser.Id && reversedItem.type == Punishment.Type.KICK && reversedItem.active)
                        {
                            foreach (var item in punishments.punishmentList)
                            {
                                if (item.punishmentID == reversedItem.punishmentID)
                                {
                                    var responseBuilder = new EmbedBuilder()
                                        .WithAuthor($"{_user.Username} [{_user.Id}]", _user.GetAvatarUrl() ?? _user.GetDefaultAvatarUrl())
                                        .WithTitle("__Unkick applied successfully__")
                                        .WithDescription($":white_check_mark: `{guildUser.Username}` [{guildUser.Id}] has been unkicked, their punishment **#{item.punishmentID}** has been set to inactive.")
                                        .WithColor(Color.Green)
                                        .WithCurrentTimestamp();

                                    var notifBuilder = new EmbedBuilder()
                                        .WithAuthor($"{guild.Name} [{guild.Id}]", guild.IconUrl)
                                        .WithTitle("__You have been unwarned__")
                                        .WithDescription($"Your kick **#{item.punishmentID}** with reason `{item.reason}` has been set to inactive.")
                                        .WithColor(Color.Green)
                                        .WithCurrentTimestamp();

                                    try
                                    {
                                        await guildUser.SendMessageAsync(embed: notifBuilder.Build());
                                    }
                                    catch (AggregateException e)
                                    {
                                        e.Handle((x) =>
                                        {
                                            if (x is HttpException && ((HttpException)x).DiscordCode == DiscordErrorCode.CannotSendMessageToUser)
                                            {
                                                responseBuilder.AddField("Note!", "I couldn't send the user a DM. They will not receive the notification.");
                                                return true;
                                            }

                                            return false;
                                        });
                                    }

                                    if (isSlashCommand) await RespondToSlashCommand(responseBuilder);
                                    else await RespondToTextCommand(responseBuilder);

                                    item.active = false;
                                    await SavePunishment(punishments);
                                    return;
                                }
                            }
                        }
                    }
                    break;
            }
        }

        private async Task HandleMuteCommand(SocketGuildUser guildUser, string duration, string reason, SocketGuild guild)
        {
            if (guildUser.GuildPermissions.KickMembers)
            {
                EmbedBuilder staffMemberPunish = new EmbedBuilder()
                    .WithAuthor($"{_user.Username} [{_user.Id}]", _user.GetAvatarUrl() ?? _user.GetDefaultAvatarUrl())
                    .WithTitle("__I can't do that!__")
                    .WithDescription($"You can't time out other staff members.")
                    .WithColor(Color.Red);

                if (isSlashCommand) await RespondToSlashCommand(staffMemberPunish);
                else await RespondToTextCommand(staffMemberPunish);

                return;
            }

            //Create Punishment in DB and save
            PunishmentFileRoot punishments = PunishmentFileRoot.GetPunishments();
            punishments.punishmentIndex++;

            Punishment punishment = new();
            punishment.targetID = guildUser.Id;
            punishment.type = Punishment.Type.MUTE;
            punishment.reason = reason;
            punishment.duration = duration;
            punishment.modID = _user.Id;
            punishment.punishmentID = punishments.punishmentIndex;
            punishment.timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            punishment.active = true;

            string days = "0";
            string hours = "0";
            string minutes = "0";

            //dont mind this
            if (duration.Contains("d"))
            {
                string[] splitD = duration.Split("d");
                days = splitD[0];
                if (splitD[1].Contains("h"))
                {
                    string[] splitH = splitD[1].Split("h");
                    hours = splitH[0];
                    if (splitH[1].Contains("m"))
                    {
                        string[] splitM = splitH[1].Split("m");
                        minutes = splitM[0];
                    }
                }

            }
            else if (duration.Contains("h"))
            {
                string[] splitH = duration.Split("h");
                hours = splitH[0];
                if (splitH[1].Contains("m"))
                {
                    string[] splitM = splitH[1].Split("m");
                    minutes = splitM[0];
                }
            }
            else if (duration.Contains("m"))
            {
                string[] splitM = duration.Split("m");
                minutes = splitM[0];
            }

            await guildUser.SetTimeOutAsync(new TimeSpan(int.Parse(days), int.Parse(hours), int.Parse(minutes), 0));

            //message duration builder
            string messageDuration = "";
            if (days != "0") messageDuration = string.Concat(days, " day(s) ");
            if (hours != "0") messageDuration = string.Concat(messageDuration, hours, " hours ");
            if (minutes != "0") messageDuration = string.Concat(messageDuration, minutes, " minutes");

            var responseBuilder = new EmbedBuilder()
                .WithAuthor($"{_user.Username} [{_user.Id}]", _user.GetAvatarUrl() ?? _user.GetDefaultAvatarUrl())
                .WithTitle("__Mute applied successfully__")
                .WithDescription($":white_check_mark: `{guildUser.Username}` [{guildUser.Id}] has been muted for __{reason}__ for __{messageDuration}__. #{punishment.punishmentID}")
                .WithColor(Color.LightOrange)
                .WithCurrentTimestamp();

            //Create User DM
            var warnBuilder = new EmbedBuilder()
                .WithAuthor($"{guild.Name} [{guild.Id}]", guild.IconUrl)
                .WithTitle("**__Ooops...It looks like you have broken the rules of the server.__**")
                .WithDescription($"You have been muted for __{reason}__ for __{messageDuration}__.")
                .AddField("Punishment ID", $"#{punishment.punishmentID}", true)
                .AddField("Punishent Type", "MUTE", true)
                .AddField("Note", "If you disagree with the action taken, please reply to this message to open a ModMail ticket.", false)
                .WithColor(Color.LightOrange)
                .WithImageUrl("https://cdn.discordapp.com/attachments/971110878638407764/1244388234981670995/lightOrange.jpg")
                .WithFooter("By joining /r/3DS, you agree that you have read our rules and that you will follow them.\r\nHowever, you have not, and this has led to a punishment.");

            //Send both
            try
            {
                punishment.notifMsgID = guildUser.SendMessageAsync(embed: warnBuilder.Build()).Result.Id;
            }
            catch (AggregateException e)
            {
                e.Handle((x) =>
                {
                    if (x is HttpException && ((HttpException)x).DiscordCode == DiscordErrorCode.CannotSendMessageToUser)
                    {
                        responseBuilder.AddField("Note!", "I couldn't send the user a DM. They will not receive the notification and won't be able to open a modmail.");
                        return true;
                    }

                    return false;
                });
            }

            punishment.notifMsgID = guildUser.SendMessageAsync(embed: warnBuilder.Build()).Result.Id;
            if (isSlashCommand) await RespondToSlashCommand(responseBuilder);
            else await RespondToTextCommand(responseBuilder);

            punishments.punishmentList.Add(punishment);

            await SavePunishment(punishments);
        }

        private async Task HandleUnmuteCommand(SocketGuildUser guildUser, SocketGuild guild)
        {
            if (guildUser.TimedOutUntil == null || guildUser.TimedOutUntil < DateTimeOffset.Now)
            {
                var notmutedBuilder = new EmbedBuilder()
                    .WithAuthor($"{_user.Username} [{_user.Id}]", _user.GetAvatarUrl() ?? _user.GetDefaultAvatarUrl())
                    .WithTitle("__User not timed out!__")
                    .WithDescription($":x: `{guildUser.Username}` [{guildUser.Id}] is not timed out.")
                    .WithColor(Color.Green)
                    .WithCurrentTimestamp();

                if (isSlashCommand) await RespondToSlashCommand(notmutedBuilder);
                else await RespondToTextCommand(notmutedBuilder);

                return;
            }
            else
            {
                await guildUser.RemoveTimeOutAsync();
            }

            PunishmentFileRoot punishments = PunishmentFileRoot.GetPunishments();
            List<Punishment> reversedPunishments = new();

            foreach (var item in punishments.punishmentList)
            {
                reversedPunishments.Add(item);
            }
            reversedPunishments.Reverse();

            foreach (var reversedItem in reversedPunishments)
            {
                if (reversedItem.targetID == guildUser.Id && reversedItem.type == Punishment.Type.MUTE && reversedItem.active)
                {
                    foreach (var item in punishments.punishmentList)
                    {
                        if (item.punishmentID == reversedItem.punishmentID)
                        {
                            var responseBuilder = new EmbedBuilder()
                                .WithAuthor($"{_user.Username} [{_user.Id}]", _user.GetAvatarUrl() ?? _user.GetDefaultAvatarUrl())
                                .WithTitle("__Unmute applied successfully__")
                                .WithDescription($":white_check_mark: `{guildUser.Username}` [{guildUser.Id}] has been unmuted, their punishment **#{item.punishmentID}** has been set to inactive.")
                                .WithColor(Color.Green)
                                .WithCurrentTimestamp();

                            var notifBuilder = new EmbedBuilder()
                                .WithAuthor($"{guild.Name} [{guild.Id}]", guild.IconUrl)
                                .WithTitle("__You have been unmuted__")
                                .WithDescription($"Your mute **#{item.punishmentID}** with reason `{item.reason}` has been set to inactive.")
                                .WithColor(Color.Green)
                                .WithCurrentTimestamp();

                            try
                            {
                                await guildUser.SendMessageAsync(embed: notifBuilder.Build());
                            }
                            catch (AggregateException e)
                            {
                                e.Handle((x) =>
                                {
                                    if (x is HttpException && ((HttpException)x).DiscordCode == DiscordErrorCode.CannotSendMessageToUser)
                                    {
                                        responseBuilder.AddField("Note!", "I couldn't send the user a DM. They will not receive the notification.");
                                        return true;
                                    }

                                    return false;
                                });
                            }

                            if (isSlashCommand) await RespondToSlashCommand(responseBuilder);
                            else await RespondToTextCommand(responseBuilder);

                            item.active = false;
                            await SavePunishment(punishments);
                            break;
                        }
                    }
                }
            }
        }

        private async Task HandlePruneCommand(SocketGuildUser? guildUser, string by, SocketTextChannel? channel, SocketGuild guild, long amount)
        {
            
            switch (by)
            {
                case "user":
                    break;
                case "channel":
                    await foreach (var item in channel.GetMessagesAsync((int)amount).Flatten())
                    {
                        await item.DeleteAsync();
                    }

                    var responseBuilder = new EmbedBuilder()
                        .WithAuthor($"{_user.Username} [{_user.Id}]", _user.GetAvatarUrl() ?? _user.GetDefaultAvatarUrl())
                        .WithTitle("__Messages deleted successfully__")
                        .WithDescription($":white_check_mark: {amount} of the latest messages were deleted from {channel.Mention}.")
                        .WithColor(Color.Green)
                        .WithCurrentTimestamp();


                    if (isSlashCommand) await RespondToSlashCommand(responseBuilder);
                    else await RespondToTextCommand(responseBuilder);

                    break;
                default:
                    break;
            }
        }

        private async Task HandleNohelpCommand(SocketGuildUser guildUser, SocketGuild guild, string reason)
        {
            //3ds
            ulong roleId = 1394395701076557844;
            //tsd
            //ulong roleId = 1244394043803304036;

            //Create Punishment in DB and save
            PunishmentFileRoot punishments = PunishmentFileRoot.GetPunishments();
            punishments.punishmentIndex++;

            Punishment punishment = new();
            punishment.targetID = guildUser.Id;
            punishment.type = Punishment.Type.NOHELP;
            punishment.reason = "N/A";
            punishment.duration = "N/A";
            punishment.modID = _user.Id;
            punishment.punishmentID = punishments.punishmentIndex;
            punishment.timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            punishment.active = true;

            //Create Moderator Log
            var responseBuilder = new EmbedBuilder()
                .WithAuthor($"{_user.Username} [{_user.Id}]", _user.GetAvatarUrl() ?? _user.GetDefaultAvatarUrl())
                .WithTitle("__Nohelp applied successfully__")
                .WithDescription($":white_check_mark: `{guildUser.Username}` [{guildUser.Id}] has been nohelped for __{reason}__. #{punishment.punishmentID}")
                .WithColor(Color.LightOrange)
                .WithCurrentTimestamp();

            //Create User DM
            var warnBuilder = new EmbedBuilder()
                .WithAuthor($"{guild.Name} [{guild.Id}]", guild.IconUrl)
                .WithTitle("**__Ooops...It looks like you have been nohelped.__**")
                .WithDescription($"You have been nohelped for __{reason}__.")
                .AddField("Punishment ID", $"#{punishment.punishmentID}", true)
                .AddField("Punishent Type", "NOHELP", true)
                .AddField("Note", "This removes your access to <#269822066474090497> and <#1019955967410065418>. If you disagree with the action taken, please reply to this message to open a ModMail ticket. ", false)
                .WithColor(Color.LightOrange)
                .WithImageUrl("https://cdn.discordapp.com/attachments/971110878638407764/1244388234981670995/lightOrange.jpg")
                .WithFooter("By joining /r/3DS, you agree that you have read our rules and that you will follow them.\r\nHowever, you have not, and this has led to a punishment.");

            await guildUser.AddRoleAsync(roleId);

            //Send both
            try
            {
                punishment.notifMsgID = guildUser.SendMessageAsync(embed: warnBuilder.Build()).Result.Id;
            }
            catch (AggregateException e)
            {
                e.Handle((x) =>
                {
                    if (x is HttpException && ((HttpException)x).DiscordCode == DiscordErrorCode.CannotSendMessageToUser)
                    {
                        responseBuilder.AddField("Note!", "I couldn't send the user a DM. They will not receive the notification and won't be able to open a modmail.");
                        return true;
                    }

                    return false;
                });
            }

            if (isSlashCommand) await RespondToSlashCommand(responseBuilder);
            else await RespondToTextCommand(responseBuilder);

            punishments.punishmentList.Add(punishment);

            await SavePunishment(punishments);
        }

        private async Task HandleYeshelpCommand(SocketGuildUser guildUser, SocketGuild guild)
        {
            //3ds
            ulong roleId = 1394395701076557844;
            //tsd
            //ulong roleId = 1244394043803304036;

            PunishmentFileRoot punishments = PunishmentFileRoot.GetPunishments();
            List<Punishment> reversedPunishments = new();

            await guildUser.RemoveRoleAsync(roleId);

            foreach (var item in punishments.punishmentList)
            {
                reversedPunishments.Add(item);
            }
            reversedPunishments.Reverse();

            foreach (var reversedItem in reversedPunishments)
            {
                if (reversedItem.targetID == guildUser.Id && reversedItem.type == Punishment.Type.NOHELP && reversedItem.active)
                {
                    foreach (var item in punishments.punishmentList)
                    {
                        if (item.punishmentID == reversedItem.punishmentID)
                        {
                            var responseBuilder = new EmbedBuilder()
                                .WithAuthor($"{_user.Username} [{_user.Id}]", _user.GetAvatarUrl() ?? _user.GetDefaultAvatarUrl())
                                .WithTitle("__Yeshelp applied successfully__")
                                .WithDescription($":white_check_mark: `{guildUser.Username}` [{guildUser.Id}] has been rehelped, their punishment **#{item.punishmentID}** has been set to inactive.")
                                .WithColor(Color.Green)
                                .WithCurrentTimestamp();

                            var notifBuilder = new EmbedBuilder()
                                .WithAuthor($"{guild.Name} [{guild.Id}]", guild.IconUrl)
                                .WithTitle("__You have been rehelped__")
                                .WithDescription($"Your nohelp **#{item.punishmentID}** has been set to inactive.")
                                .WithColor(Color.Green)
                                .WithCurrentTimestamp();

                            try
                            {
                                await guildUser.SendMessageAsync(embed: notifBuilder.Build());
                            }
                            catch (AggregateException e)
                            {
                                e.Handle((x) =>
                                {
                                    if (x is HttpException && ((HttpException)x).DiscordCode == DiscordErrorCode.CannotSendMessageToUser)
                                    {
                                        responseBuilder.AddField("Note!", "I couldn't send the user a DM. They will not receive the notification.");
                                        return true;
                                    }

                                    return false;
                                });
                            }

                            if (isSlashCommand) await RespondToSlashCommand(responseBuilder);
                            else await RespondToTextCommand(responseBuilder);

                            item.active = false;
                            await SavePunishment(punishments);
                            break;
                        }
                    }
                }
            }
        }

        public async Task HandleWarnCommand(SocketGuildUser guildUser, string reason, SocketGuild guild)
        {
            //Create Punishment in DB and save
            PunishmentFileRoot punishments = PunishmentFileRoot.GetPunishments();
            punishments.punishmentIndex++;

            Punishment punishment = new();
            punishment.targetID = guildUser.Id;
            punishment.type = Punishment.Type.WARN;
            punishment.reason = reason;
            punishment.duration = "N/A";
            punishment.modID = _user.Id;
            punishment.punishmentID = punishments.punishmentIndex;
            punishment.timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            punishment.active = true;

            //Create Moderator Log
            var responseBuilder = new EmbedBuilder()
                .WithAuthor($"{_user.Username} [{_user.Id}]", _user.GetAvatarUrl() ?? _user.GetDefaultAvatarUrl())
                .WithTitle("__Warn applied successfully__")
                .WithDescription($":white_check_mark: `{guildUser.Username}` [{guildUser.Id}] has been warned for __{reason}__. #{punishment.punishmentID}")
                .WithColor(Color.LightOrange)
                .WithCurrentTimestamp();

            //Create User DM
            var warnBuilder = new EmbedBuilder()
                .WithAuthor($"{guild.Name} [{guild.Id}]", guild.IconUrl)
                .WithTitle("**__Ooops...It looks like you have broken the rules of the server.__**")
                .WithDescription($"You have been warned for __{reason}__.")
                .AddField("Punishment ID", $"#{punishment.punishmentID}", true)
                .AddField("Punishent Type", "WARN", true)
                .AddField("Note", "This is just a warning, but if you keep breaking the rules, you may get further punishment. If you disagree with the action taken, please reply to this message to open a ModMail ticket. ", false)
                .WithColor(Color.LightOrange)
                .WithImageUrl("https://cdn.discordapp.com/attachments/971110878638407764/1244388234981670995/lightOrange.jpg")
                .WithFooter("By joining /r/3DS, you agree that you have read our rules and that you will follow them.\r\nHowever, you have not, and this has led to a punishment.");

            //Send both
            try
            {
                punishment.notifMsgID = guildUser.SendMessageAsync(embed: warnBuilder.Build()).Result.Id;
            }
            catch (AggregateException e)
            {
                e.Handle((x) =>
                {
                    if (x is HttpException && ((HttpException)x).DiscordCode == DiscordErrorCode.CannotSendMessageToUser || ((HttpException)x).DiscordCode == DiscordErrorCode.CannotSendMessagesToThisUserDueToHavingNoMutualGuilds)
                    {
                        responseBuilder.AddField("Note!", "I couldn't send the user a DM. They will not receive the notification and won't be able to open a modmail.");
                        return true;
                    }

                    return false;
                });
            }

            if (isSlashCommand) await RespondToSlashCommand(responseBuilder);
            else await RespondToTextCommand(responseBuilder);

            punishments.punishmentList.Add(punishment);

            await SavePunishment(punishments);
        }

        private async Task HandleUnwarnCommand(SocketGuildUser? guildUser, string by, string? valueID, SocketGuild guild)
        {
            PunishmentFileRoot punishments = PunishmentFileRoot.GetPunishments();
            List<Punishment> reversedPunishments = new List<Punishment>(punishments.punishmentList);

            reversedPunishments.Reverse();

            switch (by)
            {
                case "id":

                    foreach (var item in punishments.punishmentList)
                    {
                        if (item.punishmentID == ulong.Parse(valueID))
                        {
                            var user = guild.GetUser(item.targetID);

                            var responseBuilder = new EmbedBuilder()
                                .WithAuthor($"{_user.Username} [{_user.Id}]", _user.GetAvatarUrl() ?? _user.GetDefaultAvatarUrl())
                                .WithTitle("__Unwarn applied successfully__")
                                .WithDescription($":white_check_mark: `{user.Username}` [{user.Id}] has been unwarned, their punishment **#{item.punishmentID}** has been set to inactive.")
                                .WithColor(Color.Green)
                                .WithCurrentTimestamp();

                            var notifBuilder = new EmbedBuilder()
                                .WithAuthor($"{guild.Name} [{guild.Id}]", guild.IconUrl)
                                .WithTitle("__You have been unwarned__")
                                .WithDescription($"Your warn **#{item.punishmentID}** with reason `{item.reason}` has been set to inactive.")
                                .WithColor(Color.Green)
                                .WithCurrentTimestamp();

                            try
                            {
                                await user.SendMessageAsync(embed: notifBuilder.Build());
                            }
                            catch (AggregateException e)
                            {
                                e.Handle((x) =>
                                {
                                    if (x is HttpException && ((HttpException)x).DiscordCode == DiscordErrorCode.CannotSendMessageToUser)
                                    {
                                        responseBuilder.AddField("Note!", "I couldn't send the user a DM. They will not receive the notification.");
                                        return true;
                                    }

                                    return false;
                                });
                            }

                            if (isSlashCommand) await RespondToSlashCommand(responseBuilder);
                            else await RespondToTextCommand(responseBuilder);

                            item.active = false;
                            await SavePunishment(punishments);
                            break;
                        }
                    }
                    break;
                case "user":

                    foreach (var reversedItem in reversedPunishments)
                    {
                        if (reversedItem.targetID == guildUser.Id && reversedItem.type == Punishment.Type.WARN && reversedItem.active)
                        {
                            foreach (var item in punishments.punishmentList)
                            {
                                if (item.punishmentID == reversedItem.punishmentID)
                                {
                                    var responseBuilder = new EmbedBuilder()
                                        .WithAuthor($"{_user.Username} [{_user.Id}]", _user.GetAvatarUrl() ?? _user.GetDefaultAvatarUrl())
                                        .WithTitle("__Unwarn applied successfully__")
                                        .WithDescription($":white_check_mark: `{guildUser.Username}` [{guildUser.Id}] has been unwarned, their punishment **#{item.punishmentID}** has been set to inactive.")
                                        .WithColor(Color.Green)
                                        .WithCurrentTimestamp();

                                    var notifBuilder = new EmbedBuilder()
                                        .WithAuthor($"{guild.Name} [{guild.Id}]", guild.IconUrl)
                                        .WithTitle("__You have been unwarned__")
                                        .WithDescription($"Your warn **#{item.punishmentID}** with reason `{item.reason}` has been set to inactive.")
                                        .WithColor(Color.Green)
                                        .WithCurrentTimestamp();

                                    try
                                    {
                                        await guildUser.SendMessageAsync(embed: notifBuilder.Build());
                                    }
                                    catch (AggregateException e)
                                    {
                                        e.Handle((x) =>
                                        {
                                            if (x is HttpException && ((HttpException)x).DiscordCode == DiscordErrorCode.CannotSendMessageToUser)
                                            {
                                                responseBuilder.AddField("Note!", "I couldn't send the user a DM. They will not receive the notification.");
                                                return true;
                                            }

                                            return false;
                                        });
                                    }

                                    if (isSlashCommand) await RespondToSlashCommand(responseBuilder);
                                    else await RespondToTextCommand(responseBuilder);

                                    item.active = false;
                                    await SavePunishment(punishments);
                                    return;
                                }
                            }
                        }
                    }
                    break;
            }
        }


        public async Task HandleGetpunishmentsCommand(SocketGuildUser? guildUser, string by, string? valueID, SocketGuild guild, int page)
        {
            PunishmentFileRoot punishments = PunishmentFileRoot.GetPunishments();
            List<Punishment> foundPunishments = new();
            List<Punishment> reversedPunishments = new List<Punishment>(punishments.punishmentList);

            int pagePunishmentIndex;
            int pagePunishmentMaxIndex = 0;

            int maxPage;

            var componentBuilder = new ComponentBuilder();
            var embedBuilder = new EmbedBuilder();

            reversedPunishments.Reverse();

            switch (by)
            {
                case "id":

                    if (ulong.Parse(valueID) > punishments.punishmentIndex)
                    {
                        var notfoundEmbedBuilder = new EmbedBuilder()
                            .WithAuthor($"Punishment #{valueID}", guild.IconUrl)
                            .WithTitle($":prohibited: Punishment not found!")
                            .WithDescription($"Try with a different ID! The most recent punishment is #{punishments.punishmentIndex}")
                            .WithImageUrl("https://cdn.discordapp.com/attachments/575033344002359298/1244756404158599210/red.jpg")
                            .WithFooter($"Requested by {_user.Username} [{_user.Id}]", _user.GetAvatarUrl() ?? _user.GetDefaultAvatarUrl())
                            .WithColor(Color.Red);

                        if (isSlashCommand) await RespondToSlashCommand(notfoundEmbedBuilder);
                        else await RespondToTextCommand(notfoundEmbedBuilder);
                    }

                    foreach (var item in punishments.punishmentList)
                    {
                        if (item.punishmentID == ulong.Parse(valueID.ToString()))
                        {
                            string typeText = getTypeTexts(item.type)[0];
                            string emote = getTypeTexts(item.type)[1];

                            var idEmbedBuilder = new EmbedBuilder()
                                .WithAuthor($"Punishment #{item.punishmentID}", guild.IconUrl)
                                .WithTitle($"{emote} {typeText} ")
                                .WithDescription($":clock8: <t:{item.timestamp}:f>\n:hourglass: [`{item.duration}`](https://www.youtube.com/watch?v=SHvhps47Lmc)\n:dart: <@{item.targetID}>\n:cop: <@{item.modID}>\n**Reason**:\n`{item.reason}`")
                                .WithImageUrl("https://cdn.discordapp.com/attachments/971110878638407764/1244388234981670995/lightOrange.jpg")
                                .WithFooter($"Requested by {_user.Username} [{_user.Id}]", _user.GetAvatarUrl() ?? _user.GetDefaultAvatarUrl())
                                .WithColor(Color.LightOrange);

                            if (isSlashCommand) await RespondToSlashCommand(idEmbedBuilder);
                            else await RespondToTextCommand(idEmbedBuilder);
                        }
                    }
                    return;

                case "moderator":

                    var valueMod = guildUser;

                    //start building the framework of the embed
                    embedBuilder = new EmbedBuilder()
                        .WithImageUrl("https://cdn.discordapp.com/attachments/971110878638407764/1244388234981670995/lightOrange.jpg")
                        .WithFooter($"Requested by {_user.Username} [{_user.Id}]", _user.GetAvatarUrl() ?? _user.GetDefaultAvatarUrl())
                        .WithColor(Color.LightOrange);

                    foreach (var item in reversedPunishments)
                    {
                        if (item.modID == valueMod.Id)
                        {
                            foundPunishments.Add(item);
                        }
                    }

                    pagePunishmentIndex = (page - 1) * 6;
                    pagePunishmentMaxIndex = Math.Min(foundPunishments.Count, pagePunishmentIndex + 6);

                    maxPage = Math.Max(int.DivRem(foundPunishments.Count + 5, 6).Quotient, 1);

                    embedBuilder.WithAuthor($"{valueMod.Username} [{valueMod.Id}] ~ Moderation History ~ Total: {foundPunishments.Count} ~ Page {page}/{maxPage}", valueMod.GetAvatarUrl() ?? valueMod.GetDefaultAvatarUrl());

                    for (int i = pagePunishmentIndex; i < pagePunishmentMaxIndex; i++)
                    {
                        Punishment item;

                        item = foundPunishments.ElementAt(i);

                        //get message and emote strings
                        string typeText = getTypeTexts(item.type)[0];
                        string emote = getTypeTexts(item.type)[1];

                        //add field for each punishment
                        embedBuilder.AddField($"{emote} {typeText}", $":clock8: <t:{item.timestamp}:f>\n:hourglass: [`{item.duration}`](https://www.youtube.com/watch?v=SHvhps47Lmc)\n:detective: <@{item.targetID}>\n:hash: **#{item.punishmentID}**\n**Reason**:\n`{item.reason}`", inline: true);

                        //and remove the punishment from the list again
                        //foundPunishments.Remove(item);
                    }

                    break;
                case "target":
                    var valueTarget = guildUser;

                    //start building the framework of the embed
                    embedBuilder = new EmbedBuilder()
                        .WithImageUrl("https://cdn.discordapp.com/attachments/971110878638407764/1244388234981670995/lightOrange.jpg")
                        .WithFooter($"Requested by {_user.Username} [{_user.Id}]", _user.GetAvatarUrl() ?? _user.GetDefaultAvatarUrl())
                        .WithColor(Color.LightOrange);

                    //Find each matching punishment...
                    foreach (var item in reversedPunishments)
                    {
                        if (item.targetID == valueTarget.Id && item.active)
                        {
                            //...and put it in a list
                            foundPunishments.Add(item);
                        }
                    }

                    pagePunishmentIndex = (page - 1) * 6;
                    pagePunishmentMaxIndex = Math.Min(foundPunishments.Count, pagePunishmentIndex + 6);

                    maxPage = Math.Max(int.DivRem(foundPunishments.Count + 5, 6).Quotient, 1);

                    embedBuilder.WithAuthor($"{valueTarget.Username} [{valueTarget.Id}] ~ Punishment History ~ Total: {foundPunishments.Count} ~ Page {page}/{maxPage}", valueTarget.GetAvatarUrl() ?? valueTarget.GetDefaultAvatarUrl());

                    for (int i = pagePunishmentIndex; i < pagePunishmentMaxIndex; i++)
                    {
                        Punishment item;

                        item = foundPunishments.ElementAt(i);

                        //get message and emote strings
                        string typeText = getTypeTexts(item.type)[0];
                        string emote = getTypeTexts(item.type)[1];

                        //add field for each punishment
                        embedBuilder.AddField($"{emote} {typeText}", $":clock8: <t:{item.timestamp}:f>\n:hourglass: [`{item.duration}`](https://www.youtube.com/watch?v=SHvhps47Lmc)\n:cop: <@{item.modID}>\n:hash: **#{item.punishmentID}**\n**Reason**:\n`{item.reason}`", inline: true);

                        //and remove the punishment from the list again
                        //foundPunishments.Remove(item);
                    }

                    break;
            }

            if (page > 1) componentBuilder.WithButton("<- Prev", $"punishment-next-{by}-{guildUser.Id}-{page - 1}");
            if (pagePunishmentMaxIndex != foundPunishments.Count)
            {
                componentBuilder.WithButton("Next ->", $"punishment-next-{by}-{guildUser.Id}-{page + 1}");
            }
            componentBuilder.WithButton("Share", $"punishment-share", ButtonStyle.Secondary);

            returnEmbedBuilder = embedBuilder;
            returnComponentBuilder = componentBuilder;

            if (page > 1) return;

            if (isSlashCommand) await RespondToSlashCommand(embedBuilder, componentBuilder);
            else await RespondToTextCommand(embedBuilder, componentBuilder);
        }

        private async Task HandleGetpunishmentsCommand(SocketGuildUser? guildUser, string by, string? valueID, SocketGuild guild)
        {
            await HandleGetpunishmentsCommand(guildUser, by, valueID, guild, 1);
        }

        private async Task HandleRoleCommand(string action, SocketGuildUser guildUser, IRole role)
        {

            if (!userHasPerms)
            {
                EmbedBuilder noPermissionBuilder = new EmbedBuilder()
                    .WithAuthor($"{_user.Username} [{_user.Id}]", _user.GetAvatarUrl() ?? _user.GetDefaultAvatarUrl())
                    .WithTitle("__No permission!__")
                    .WithDescription($"You do not have access to the command `/role`")
                    .WithCurrentTimestamp()
                    .WithColor(Color.Red);

                await _command.FollowupAsync(embed: noPermissionBuilder.Build(), ephemeral: true);

                return;
            }

            switch (action)
            {
                case "add":

                    if (role.Id == 259871228406267905)
                    {
                        EmbedBuilder badRoleBuilder = new EmbedBuilder()
                            .WithAuthor($"{_user.Username} [{_user.Id}]", _user.GetAvatarUrl() ?? _user.GetDefaultAvatarUrl())
                            .WithTitle("__No permission!__")
                            .WithDescription($"You cannot assign that role!")
                            .WithCurrentTimestamp()
                            .WithColor(Color.Red);

                        if (isSlashCommand) await RespondToSlashCommand(badRoleBuilder);
                        else await RespondToTextCommand(badRoleBuilder);

                        return;
                    }

                    if (guildUser.Roles.Contains(role))
                    {
                        EmbedBuilder badRoleBuilder = new EmbedBuilder()
                            .WithAuthor($"{_user.Username} [{_user.Id}]", _user.GetAvatarUrl() ?? _user.GetDefaultAvatarUrl())
                            .WithTitle("__Can't give role!__")
                            .WithDescription($"*{guildUser.Username} `[{guildUser.Id}]`* already has {role.Mention}. Try removing it first.")
                            .WithCurrentTimestamp()
                            .WithColor(Color.Red);

                        await _command.FollowupAsync(embed: badRoleBuilder.Build(), ephemeral: true);

                        return;
                    }

                    try
                    {
                        await guildUser.AddRoleAsync(role);
                    }
                    catch (Exception ex)
                    {
                        var failBuilder = new EmbedBuilder()
                            .WithAuthor($"{_user.Username} [{_user.Id}]", _user.GetAvatarUrl() ?? _user.GetDefaultAvatarUrl())
                            .WithTitle($"Something went wrong!")
                            .WithDescription($"Couldnt give role {role.Mention} to *{guildUser.Username} `[{guildUser.Id}]`*.\n" +
                            $"Error: `{ex.Message}`")
                            .WithColor(Color.Red);

                        if (isSlashCommand) await RespondToSlashCommand(failBuilder);
                        else await RespondToTextCommand(failBuilder);

                        //Console.WriteLine(ex.ToString());
                        log.Write(Serilog.Events.LogEventLevel.Error, ex.StackTrace);
                        return;
                    }

                    var addedBuilder = new EmbedBuilder()
                        .WithAuthor($"{_user.Username} [{_user.Id}]", _user.GetAvatarUrl() ?? _user.GetDefaultAvatarUrl())
                        .WithTitle($"Role added!")
                        .WithDescription($"You have successfully added {role.Mention} to *{guildUser.Username} `[{guildUser.Id}]`*.")
                        .WithColor(role.Color);

                    if (isSlashCommand) await RespondToSlashCommand(addedBuilder);
                    else await RespondToTextCommand(addedBuilder);

                    break;
                case "remove":

                    if (!guildUser.Roles.Contains(role))
                    {
                        EmbedBuilder badRoleBuilder = new EmbedBuilder()
                            .WithAuthor($"{_user.Username} [{_user.Id}]", _user.GetAvatarUrl() ?? _user.GetDefaultAvatarUrl())
                            .WithTitle("__Can't remove role!__")
                            .WithDescription($"*{guildUser.Username} `[{guildUser.Id}]`* does not have {role.Mention}. Try adding it first.")
                            .WithCurrentTimestamp()
                            .WithColor(Color.Red);

                        await _command.FollowupAsync(embed: badRoleBuilder.Build(), ephemeral: true);

                        return;
                    }

                    try
                    {
                        await guildUser.RemoveRoleAsync(role);
                    }
                    catch (Exception ex)
                    {
                        var failBuilder = new EmbedBuilder()
                            .WithAuthor($"{_user.Username} [{_user.Id}]", _user.GetAvatarUrl() ?? _user.GetDefaultAvatarUrl())
                            .WithTitle($"Something went wrong!")
                            .WithDescription($"Couldnt remove {role.Mention} from *{guildUser.Username} `[{guildUser.Id}]`*.\n" +
                            $"Error: `{ex.Message}`")
                            .WithColor(Color.Red);

                        if (isSlashCommand) await RespondToSlashCommand(failBuilder);
                        else await RespondToTextCommand(failBuilder);

                        //Console.WriteLine(ex.ToString());
                        log.Write(Serilog.Events.LogEventLevel.Error, ex.StackTrace);
                        return;
                    }

                    var removedBuilder = new EmbedBuilder()
                        .WithAuthor($"{_user.Username} [{_user.Id}]", _user.GetAvatarUrl() ?? _user.GetDefaultAvatarUrl())
                        .WithTitle($"Role removed!")
                        .WithDescription($"You have successfully removed {role.Mention} from *{guildUser.Username} `[{guildUser.Id}]`*.")
                        .WithColor(role.Color);

                    if (isSlashCommand) await RespondToSlashCommand(removedBuilder);
                    else await RespondToTextCommand(removedBuilder);

                    break;
            }



        }

        private async Task HandleDenyCommand(ulong userId, SocketGuild guild)
        {
            SocketUser user;
            user = guild.GetUser(userId);

            var responseBuilder = new EmbedBuilder()
                .WithAuthor($"{_user.Username} [{_user.Id}]", _user.GetAvatarUrl() ?? _user.GetDefaultAvatarUrl())
                .WithTitle($"Application successfully denied!")
                .WithDescription($"You have successfully denied the application of {user.Username} `[{user.Id}]`. They will receive the unfortunate news in DMs.")
                .WithColor(Color.Green);

            if (isSlashCommand) await RespondToSlashCommand(responseBuilder);
            else await RespondToTextCommand(responseBuilder);

            var notifBuilder = new EmbedBuilder()
                .WithAuthor($"{guild.Name} [{guild.Id}]", guild.IconUrl)
                .WithTitle($"__Your staff application__")
                .WithDescription($"Hey there! Thank you for applying. Our team has reviewed your application " +
                "& we regret to inform you that you were not chosen for moderator as you do not fulfill our requirements.\n\n" +
                "However we appreciate you taking interest & time to apply, your dedication is appreciated. We hope you continue to be a part of " +
                "& engage with our community.\n\n" +
                "You may reapply for the position once the next round of staff applications are announced, Good Luck!\n\n" +
                "Kind regards,\nStaff Team at r/3DS Discord")
                .WithColor(Color.Red)
                .WithImageUrl("https://cdn.discordapp.com/attachments/575033344002359298/1244756404158599210/red.jpg")
                .WithFooter("Thank you for your interest in becoming a part of the team!");

            try
            {
                await user.SendMessageAsync(embed: notifBuilder.Build());
            }
            catch (HttpException e)
            {
                if (e.DiscordCode == DiscordErrorCode.CannotSendMessageToUser)
                {
                    responseBuilder.AddField("Note!", "I couldn't send the user a DM. They will not receive the news.");
                }
            }

        }

        private async Task HandleAcceptCommand(ulong userId, SocketGuild guild)
        {
            SocketGuildUser user;
            user = guild.GetUser(userId);

            var responseBuilder = new EmbedBuilder()
                .WithAuthor($"{_user.Username} [{_user.Id}]", _user.GetAvatarUrl() ?? _user.GetDefaultAvatarUrl())
                .WithTitle($"Application successfully accetped!")
                .WithDescription($"You have successfully accepted the application of {user.Username} `[{user.Id}]`. They will receive the great news in DMs.")
                .WithColor(Color.Green);

            if (isSlashCommand) await RespondToSlashCommand(responseBuilder);
            else await RespondToTextCommand(responseBuilder);

            var notifBuilder = new EmbedBuilder()
                .WithAuthor($"{guild.Name} [{guild.Id}]", guild.IconUrl)
                .WithTitle($"__Your staff application__")
                .WithDescription($"Hey there! Thanks for applying! Our staff team has reviewed your application" +
                " & have determined that you fit our requirements for **Moderator**" +
                " *Woohoo!* <:honk:640354545461100606> Below are the next steps of the application process.\n\n" +
                "You've automatically been assigned the necessary roles to begin your staff training! " +
                "Head on over to [#discord-mod-talk](https://canary.discord.com/channels/248504507430993921/248509081789136896) to begin your staff journey!\n\n" +
                "Thank you again for taking the time to apply to become a member of our talented staff team.\n\n" +
                "Best regards,\nStaff Team at r/3DS Discord")
                .WithColor(Color.Green)
                .WithImageUrl("https://cdn.discordapp.com/attachments/575033344002359298/1244756751249576006/green.jpg")
                .WithFooter("Thank you for your interest in becoming a part of the team!");

            try
            {
                await user.SendMessageAsync(embed: notifBuilder.Build());
            }
            catch (HttpException e)
            {
                if (e.DiscordCode == DiscordErrorCode.CannotSendMessageToUser)
                {
                    responseBuilder.AddField("Note!", "I couldn't send the user a DM. They will not receive the news. But they will still be assigned the roles.");
                }
            }

            await user.AddRoleAsync(248505366239772682);
            await user.AddRoleAsync(1267031294030778368);
        }

        private async Task HandleSayCommand()
        {
            if (_user == null) return;
            if (_user.IsBot) return;

            var msg = _message;

            string message = msg.Content.Remove(0, 5).TrimStart();

            var embedBuilder = new EmbedBuilder()
                .WithAuthor($"{_message.Author.Username} [{_message.Author.Id}]", _message.Author.GetAvatarUrl() ?? _message.Author.GetDefaultAvatarUrl())
                .WithTitle("__I can't do that!__")
                .WithDescription($"You think you're funny?!")
                .WithColor(Color.Red)
                .WithCurrentTimestamp();

            if (message.StartsWith("?") && modCommands.Any(message.Substring(1).StartsWith))
            {
                await _userMessage.ReplyAsync(embed: embedBuilder.Build());
                return;
            }

            if (message.Contains("@everyone") || message.Contains("@here"))
            {
                await _userMessage.ReplyAsync(embed: embedBuilder.Build());
                return;
            }


            if (_userMessage.Reference != null)
            {
                await _message.DeleteAsync();
                await _userMessage.ReferencedMessage.ReplyAsync(message);
            }
            else
            {
                await _message.DeleteAsync();
                await msg.Channel.SendMessageAsync(message);
            }

        }

        private async Task HandleNoCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithDescription($"{No.GetRandomNo().reason}");

            if (isSlashCommand) await RespondToSlashCommand(replyBuilder);
            else await RespondToTextCommand(replyBuilder);
        }

        private async Task HandlePingCommand()
        {
            Ping ping = new Ping();
            List<long> pings = new List<long>();

            for (int i = 0; i < 4; i++)
            {
                PingReply reply = ping.Send("latency.discord.media", 10000);
                pings.Add(reply.RoundtripTime);
            }

            var responseBuilder = new EmbedBuilder()
                .WithAuthor($"{_user.Username} [{_user.Id}]", _user.GetAvatarUrl() ?? _user.GetDefaultAvatarUrl())
                .WithTitle(":ping_pong: Pong!")
                .WithDescription($"My current ping: **{Math.Truncate(pings.Average())}**ms")
                .WithFooter("Average of 5 pings to latency.discord.media")
                .WithColor(Color.Green)
                .WithCurrentTimestamp();

            if (isSlashCommand) await RespondToSlashCommand(responseBuilder);
            else await RespondToTextCommand(responseBuilder);
        }

        private async Task HandleFormatCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle($"About SD-Card formatting")
                .WithDescription($"For general information, please check [the FAQ](https://discord.com/channels/248504507430993921/1270692745056485417/1271329343058214923)\n" +
                $"For further information, please check [the guide](https://wiki.hacks.guide/wiki/Formatting_an_SD_card)\n\n" +
                $"The 3DS family can only read SD-Cards if theyre formatted in **FAT32**.\n" +
                $"For cards **32GB** or __under__, formatting is not required before use unless the SD card has previously been formatted to something other than FAT32. If this is the case, use [the guide](https://wiki.hacks.guide/wiki/Formatting_an_SD_card).\n" +
                $"For cards __above__ **32GB** use [the guide](https://wiki.hacks.guide/wiki/Formatting_an_SD_card).\n" +
                $"**64GB** cards need an **Allocation unit size** of __32KB/32768 bytes__,\n **128GB** need __64KB/65536 bytes__.\n" +
                $"Cards above **128GB** are __not__ recommended because of performance issues.");

            await RespondToInfoCommand(replyBuilder);
        }

        private async Task HandleFormatbutgoodCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle($"About SD-Card formatting")
                .WithDescription($"format your card to fat32");

            await RespondToInfoCommand(replyBuilder);
        }

        private async Task HandleSDCommand(string subcommand)
        {
            string title = "Oops!";
            string description = "Something went wrong!";
            Color color = Color.DarkerGrey;

            if (string.IsNullOrEmpty(subcommand))
            {
                title = "About SD-Cards";
                description = "For general information, please check [the FAQ](https://discord.com/channels/248504507430993921/1270692745056485417/1271329343058214923)\n\n" +
                $"The 3DS family *can* take cards up to 2TB. However this is not recommended as you will run into issues with cards larger than 128GB.\n" +
                $"Cards **above 32GB** will have to be specially formatted. Consult `?formatting` for more information.\n" +
                $"Buy SD cards from reputable brands(Samsung, Kingston, Lexar, etc...). Never buy used cards or cards from questionable sources like AliExpress or Wish. Due to quality issues, SanDisk SD cards are not recommended at this time.\n" +
                $"Card speed is irrelevant for the 3DS as it is limited to 4MB/s (Class 4). Faster speeds will only benefit you when transferring files from your PC to the card.";
                color = Color.Purple;
            }
            else
            {
                switch (subcommand)
                {
                    case "transfer":
                        title = "Switching SD-Cards";
                        description = "1) Make sure your new SD-Card is in FAT32. Check `?format` for more information.\n" +
                            "2) Copy all of the files and folders on the old SD-Card to a folder on your PC.\n" +
                            "3) Safely eject the SD-Card from your computer and insert the new one.\n" +
                            "4) Copy all of the files from your PC to the new SD-Card.\n" +
                            "5) Done!";
                        break;
                    default:
                        title = "About SD-Cards";
                        description = "For general information, please check[the FAQ](https://discord.com/channels/248504507430993921/1270692745056485417/1271329343058214923)\n\n" +
                        $"The 3DS family *can* take cards up to 2TB. However this is not recommended as you will run into issues with cards larger than 128GB.\n" +
                        $"Cards **above 32GB** will have to be specially formatted. Consult `?formatting` for more information.\n" +
                        $"Buy SD cards from reputable brands(Samsung, Kingston, Lexar, etc...). Never buy used cards or cards from questionable sources like AliExpress or Wish. Due to quality issues, SanDisk SD cards are not recommended at this time.\n" +
                        $"Card speed is irrelevant for the 3DS as it is limited to 4MB/s (Class 4). Faster speeds will only benefit you when transferring files from your PC to the card.";
                        color = Color.Purple;
                        break;
                }
            }

            var replyBuilder = new EmbedBuilder()
                .WithTitle(title)
                .WithColor(color)
                .WithDescription(description);

            await RespondToInfoCommand(replyBuilder);
        }

        private async Task HandleFileExtensionCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle("About Enabling File Extensions")
                .WithDescription("__Windows 11:__\n" +
                "1) Open File Explorer.\n" +
                "2) Click the \"View\" option in the toolbar at the top of the window.\n" +
                "3) Hover over \"Show\".\n" +
                "4) Check \"File name extensions\".\n\n" +
                "__Windows 10/8.1/8:__\n" +
                "1) Open File Explorer.\n" +
                "2) Click \"View\" at the top of the window.\n" +
                "3) Check \"File name extensions\".\n\n" +
                "__Windows 7:__\n" +
                "1) Open the start menu by clicking on it or using the Windows key.\n" +
                "2) Search \"Folder Options\" and select it.\n" +
                "3) Click \"View\" at the top of the window.\n" +
                "4) Uncheck \"Hide extensions for known file types\".");
            
            await RespondToInfoCommand(replyBuilder);
            
        }

        private async Task HandlePiracyCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle("About Piracy")
                .WithDescription("Piracy is **illegal** and against **Discord TOS**, so we do NOT allow any discussion of it.\n" +
                "We also can not help with troubleshooting pirated games.\n\n" +
                "Homebrew and 'hacking' does not automatically mean illegally downloading games or any other copyrighted content.\n" +
                "Piracy paints the homebrew community in a bad light in legislators and publishers eyes and gives console makers more incentive to lock down their systems, making the jobs of volunteer " +
                "homebrew developers harder and harder.\n\n" +
                "Any discussion of piracy or mentioning/sharing links to sites/applications enabling it will be met with a warning; pushback will lead to harsher punishments.");

            await RespondToInfoCommand(replyBuilder);

        }

        private async Task HandlePiracybutgoodCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle("About Piracy")
                .WithDescription("do whatever we arent nintendo");

            await RespondToInfoCommand(replyBuilder);

        }

        private async Task HandleScreenCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle("About TN vs IPS panels")
                .WithDescription("In short, the differences are not significant. While the IPS vs TN differences are significant on something like a PC monitor, the differences on a 3DS system are negligible when viewed directly.\n\n" +
                "**IPS Screens**\n+ Larger viewing angle.\n+ More vivid colors.\n\\- People often complain of a scanline effect when comparing closely with a TN screen.\n\\- Suffers from 'crushed blacks', which means that detail in dark areas is often lost.\n\\- Uses slightly more power, decreasing battery life.\n\n" +
                "**TN Screens**\n+ Detail isn't lost in dark areas.\n\\- More ghosting\n\\- Reduced viewing angle/wash out at extreme angles.\n\\- Colors are slightly duller.\n\n" +
                "To tell which panels your console has, look at your 3DS from the side or bottom. If the color fades/the screen goes white, it's TN. If it doesn't, it's IPS. If your 3ds has CFW, you can check in the Rosalina menu or with [3DSident](https://github.com/joel16/3DSident/releases) by selecting \"System Info\".");

            await RespondToInfoCommand(replyBuilder);

        }

        private async Task HandlePretendoCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle("Installing Pretendo")
                .WithDescription("1) Search \"nimbus\" in Universal Updater and download it.\n" +
                "2) Turn on `enable game patching` and `enable loading external firms and modules` in the Luma configuration menu (select + power).\n" +
                "3) Launch Nimbus and select Pretendo. Your console will restart.");
            
            await RespondToInfoCommand(replyBuilder);
        }

        private async Task HandleCitraCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle("About Citra and emulation")
                .WithDescription("Since the lawsuit against Citra developers, Nintendo has been attacking communities providing support for Citra and other 3DS emulators.\n\n" +
                "We will not help you with emulating the 3DS on other devices, with the exception of **Azahar**.\n");

            await RespondToInfoCommand(replyBuilder);
        }

        private async Task HandleGuideCommand(string section)
        {
            string title = "Oops!";
            string description = "Something went wrong!";
            Color color = Color.DarkerGrey;

            if (string.IsNullOrEmpty(section))
            {
                title = "About guides";
                description = "The guide is available at **[3ds.hacks.guide](https://3ds.hacks.guide/)**, use that when hacking your system!\n\n" +
                $"__3ds.hacks.guide__ is an easy to use, step by step guide that is always kept up to date by the community. If you are having issues during the process feel free to ask for help here " +
                $"and we will try to solve your issue!";
                color = Color.Purple;
            }
            else
            {
                switch (section)
                {
                    case "transfer":
                        title = "Doing a system transfer";
                        description = "1) If the new console isn't hacked already, install CFW on the new console using [**the guide**](https://3ds.hacks.guide)\n" +
                            "2) Do a system transfer normally. Choose **'Don't use the guide'** then **'PC-based transfer'** if asked.\n" +
                            "3) On the new console, download [faketik](https://github.com/ihaveamac/faketik/releases/latest) and place `faketik.3dsx` in the `3ds` folder on your SD root.\n" +
                            "4) Launch the **Homebrew Launcher** on the new console. [Follow this](https://wiki.hacks.guide/wiki/3DS:Troubleshooting/manually_entering_homebrew_launcher) if you don't know how.\n" +
                            "5) Once you are in the Homebrew Launcher, run **faketik**.\n" +
                            "6) Your Homebrew apps should appear on the homescreen!\n\n" +
                            "*Taken from [the guides FAQ](https://3ds.hacks.guide/faq)*";
                        color = Color.Teal;
                        break;
                    case "cfwupdate":
                        title = "Updating Luma";
                        description = "To update your Luma installation,\n1) [Download Luma3DS](https://github.com/LumaTeam/Luma3DS/releases/latest)\n" +
                            "2) Insert your SD card into your computer.\n" +
                            "3) Copy `boot.3dsx`, `boot.firm` and the `config` folder from the `.zip` to the root of your SD card.\n" +
                            "4) Reinsert the SD card into your console and power it up!\n\n" +
                            "*Taken from [the guide](https://3ds.hacks.guide/restoring-updating-cfw)*";
                        color = Color.Magenta;
                        break;
                    case "systemupdate":
                        title = "Updating your System";
                        description = "**If you plan on hacking your system**\n" +
                            "Currently **every system version** is **hackable**, though there might be **easier** methods **for older versions**.\n" +
                            "Check [the guide](https://3ds.hacks.guide/get-started) for the **available methods** for your systems version.\n\n" +
                            "**If your system is already hacked**\n" +
                            "It's advised to **wait a bit** to see if [Luma3DS](https://github.com/LumaTeam/Luma3DS/releases/latest) needs to be updated **before** you update your system.\n" +
                            "Though it is **unlikely** that a system update would break Luma.\n\n" +
                            "*Referencing [the guides FAQ](https://3ds.hacks.guide/faq)*";
                        color = Color.DarkTeal;
                        break;
                    case "regionchange":
                        title = "Changing your consoles region";
                        description = "If you have **Luma3DS** installed you can play out-of-region games (ex. **U**S games on **E**uropean consoles) without having to region change.\n" +
                            "But especially for **J**a**P**anese, **K**o**R**ean, **T**ai**W**anese and **C**hi**N**ese consoles where you can't set the UI language to english, region changing is needed.\n" +
                            "Region changing is an involved process- if you already have CFW, please follow [the guide](https://3ds.hacks.guide/region-changing)\n" +
                            "Otherwise you need to [hack your console first](https://3ds.hacks.guide)";
                        color = Color.LightOrange;
                        break;
                    case "videoguides":
                    case "videoguide":
                    case "vguide":
                    case "vguides":
                        title = "About video guides";
                        description = "Please **only use [3ds.hacks.guide](https://3ds.hacks.guide/)** when hacking your system.\n\n" +
                        $"__3ds.hacks.guide__ is always kept up to date by the community and is a constant that allows us to effectively help you when you stumble upon an issue, since we know what process you followed.\n" +
                        $"Other written and video guides are often out of date, or provide spotty information so you are advised **against** using them. If you still decide to follow one, you are **on your own** as " +
                        $"we will __not__ be able to offer help in case something goes wrong. We also strongly advise **against** using AI tools as they frequently give inaccurate or dangerous advice.";
                        color = Color.Red;
                        break;
                    default:
                        title = "About guides";
                        description = "The guide is available at **[3ds.hacks.guide](https://3ds.hacks.guide/)**, use that when hacking your system!\n\n" +
                        $"__3ds.hacks.guide__ is an easy to use, step by step guide that is always kept up to date by the community. If you are having issues during the process feel free to ask for help here " +
                        $"and we will try to solve your issue!";
                        color = Color.Purple;
                        break;
                }
            }


            var replyBuilder = new EmbedBuilder()
                .WithTitle(title)
                .WithColor(color)
                .WithDescription(description);

            await RespondToInfoCommand(replyBuilder);

        }

        private async Task HandleDiffCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle("About 'New'3DS vs 'Old'3DS")
                .WithDescription("A detailed description of all the models can be found in the **[FAQ](https://canary.discord.com/channels/248504507430993921/1270692745056485417/1270702483966005290)**\n\n" +
                "Briefly explained, the **New 3DS** models have 6 times the CPU power, and double the RAM compared to 'Old' models. New models have **faster game load times**, " +
                "**face tracking** for a better 3D expirence, some **[exclusive games](https://www.reddit.com/r/3DS/wiki/exclusives)** that use the new models ZL/ZR buttons and the 'C-Stick', and a much more powerful web browser.\n" +
                "Noteworthy is that the Old 3DS uses **full sized** SD cards while the new models use **microSD** cards.\n" +
                "You can also customize your New 3DS **non-XL** console with **faceplates** in different designs.\n" +
                "New models have slightly longer battery life than non-New models.");

            await RespondToInfoCommand(replyBuilder);

        }

        private async Task HandleModelCommand(string model)
        {
            EmbedBuilder replyBuilder = new();

            switch (model)
            {
                case "o3ds":
                case "3ds":
                    replyBuilder = new EmbedBuilder()
                        .WithTitle("About the Old 3DS")
                        .WithDescription("__Pros:__\n" +
                        "- Cheapest foldable 3DS model\n" +
                        "- Supports the Circle Pad Pro accessory\n" +
                        "- Best pixel density of all the models, along with the 2DS, as it has the smallest screen size and the pixels have not been enlarged\n" +
                        "- Most model colours to choose from\n" +
                        "- If buying used, the Original 3DS model has the highest chance of having an Ambassador Certificate included\n" +
                        "- Optional 3D effect on the top screen\n" +
                        "- Includes stereo speakers\n" +
                        "- Easy SD card access\n\n" +
                        "__Neutral:__\n" +
                        "- Smallest 3DS model, which is good for small hands but not for larger hands\n" +
                        "- Metallic, retractable stylus\n" +
                        "- Same battery life as the 3DS XL\n" +
                        "- Cover plates have a gloss finish as opposed to a matte one; this means the console looks shiny but gets easily marked by fingerprints\n" +
                        "- Lightest 3DS model\n" +
                        "- Supports a regular sized SD card\n\n" +
                        "__Cons:__\n" +
                        "- Sharp edges around the console, which may cause discomfort when playing\n" +
                        "- Some early models had insufficient rubber bumpers, allowing the bottom screen bezel to scratch the top screen when closed\n" +
                        "- 3D slider does not lock into the off position\n" +
                        "- Has a shorter battery life than the New 3DS and New 3DS XL\n\n" +
                        "Check `?n3ds` to see the differences between the New and \"Old\" 3DS models.");
                    break;
                case "o3dsxl":
                case "3dsxl":
                    replyBuilder = new EmbedBuilder()
                        .WithTitle("About the Old 3DS XL")
                        .WithDescription("__Pros:__\n" +
                        "- Cheaper than the New 3DS and New 3DS XL\n" +
                        "- Longer battery life than the Original 3DS\n" +
                        "- Supports the Circle Pad Pro accessory\n" +
                        "- 3D slider locks into the off position\n" +
                        "- Largest selection of special editions and accessories in most regions\n" +
                        "- Smoother edges around the console, causing less discomfort than the Original 3DS’s sharp edges\n" +
                        "- Optional 3D effect on the top screen\n" +
                        "- Includes stereo speakers\n" +
                        "- Easy SD card access\n\n" +
                        "__Neutral:__\n" +
                        "- Bigger than the Original 3DS, with 90% larger screens; good for big hands but not for smaller hands\n" +
                        "- Large, non-retractable plastic stylus\n" +
                        "- If buying used, there is a lower chance that an Ambassador Certificate will be included compared to the Original 3DS model\n" +
                        "- Cover plates have a matte finish, as opposed to a gloss one; this means the console does not look shiny but also doesn’t get as easily marked by fingerprints\n" +
                        "- Heaviest 3DS model\n" +
                        "- Supports a regular sized SD card\n\n" +
                        "__Cons:__\n" +
                        "- Quieter speakers than all models except the 2DS\n" +
                        "- Most expensive Old model\n" +
                        "- Hinge is prone to snapping\n" +
                        "- Lowest screen brightness of the 3DS models\n" +
                        "- Shorter battery life than the New 3DS and New 3DS XL\n" +
                        "- Has the lowest pixel density along with the New 3DS XL and New 2DS XL, as it has the largest screen size and the pixels have been enlarged the most\n\n" +
                        "Check `?n3ds` to see the differences between the New and \"Old\" 3DS models.");
                    break;
                case "n2ds":
                case "new2ds":
                    replyBuilder = new EmbedBuilder()
                        .WithTitle("About the New 2DS")
                        .WithDescription("__Cons:__\n" +
                        "- Does not exist.\n");
                    break;
                case "o2ds":
                case "2ds":
                    replyBuilder = new EmbedBuilder()
                        .WithTitle("About the Old 2DS")
                        .WithDescription("__Pros:__\n" +
                        "- Cheapest 3DS model\n" +
                        "- Best pixel density of all the models, along with the Original 3DS, as it has the smallest screen size and the pixels have not been enlarged\n" +
                        "- Rounded edges around the console, causing less discomfort than the Original 3DS’s sharp edges\n" +
                        "- Most difficult 3DS model to break\n" +
                        "- Easy SD card access\n\n" +
                        "__Neutral:__\n" +
                        "- Slightly larger and a different shape to the Original 3DS; often considered comfortable for most hand sizes\n" +
                        "- Large, non-retractable plastic stylus\n" +
                        "- Same battery life as the Original 3DS\n" +
                        "- Semi-transparent colour options to choose from\n" +
                        "- If buying used, there is a lower chance that an Ambassador Certificate will be included compared to the Original 3DS model\n" +
                        "- Some models have a matte finish, as opposed to a gloss one; this means the console does not look shiny but also doesn’t get as easily marked by fingerprints\n" +
                        "- Does not have a hinge and cannot be folded\n" +
                        "- Slightly heavier than the Original 3DS model, and is lighter than the other models\n" +
                        "- Supports a regular sized SD card\n\n" +
                        "__Cons:__\n" +
                        "- No 3D feature\n" +
                        "- Mono speakers instead of stereo, however stereo sound can be achieved through headphone use\n" +
                        "- Does not support the Circle Pad Pro accessory\n" +
                        "- Does not support the charging cradle\n" +
                        "- Quietest speakers out of all models\n" +
                        "- Smallest screen of all models\n" +
                        "- Although it has rounded edges, the edges aren’t as smooth as the 3DS XL, New 3DS, and New 3DS XL\n\n" +
                        "- Shorter battery life than the New 3DS and New 3DS XL\n" +
                        "Check `?n3ds` to see the differences between the New and \"Old\" 3DS models.");
                    break;
                case "n3ds":
                case "new3ds":
                    replyBuilder = new EmbedBuilder()
                        .WithTitle("About the New 3DS")
                        .WithDescription("__Pros:__\n" +
                        "- Customizable with a wide range of faceplates\n" +
                        "- Includes a higher pixel density than the XL models\n" +
                        "- The 3D slider locks into the off position\n" +
                        "- Includes smoother edges around the console, causing less discomfort than the original 3DS’s sharp edges\n" +
                        "- The hinge, along with the New 3DS XL, are the most robust of all the models\n" +
                        "- More durable than the Original 3DS model\n" +
                        "- Optional 3D effect on the top screen\n" +
                        "- Includes stereo speakers\n" +
                        "- Is louder than the 3DS XL and 2DS, and the same volume as the other models\n\n" +
                        "__Neutral:__\n" +
                        "- Slightly larger than the original 3DS model, and smaller than the XL models; still good for small hands\n" +
                        "- Includes a matte finish, as opposed to a gloss one; this means the console does not look shiny but also doesn’t get as easily marked by fingerprints\n" +
                        "- If buying used, there is a lower chance that an Ambassador Certificate will be included compared to the original 3DS model\n" +
                        "- Is lighter than the XL models, but heavier than the original 3DS and 2DS\n" +
                        "- Supports a microSD card\n\n" +
                        "__Cons:__\n" +
                        "- Second most expensive model in most regions, most expensive model in the NA region\n" +
                        "- Lower pixel density than the Original 3DS\n" +
                        "- Small, flimsy, non-retractable plastic stylus\n" +
                        "- Slightly shorter battery life than the New 3DS XL\n" +
                        "- Does not have special edition releases, and very limited colour options\n" +
                        "- Backplate needs to be removed to access the microSD card\n\n" +
                        "Check `?n3ds` to see the differences between the New and \"Old\" 3DS models.");
                    break;
                case "n3dsxl":
                case "new3dsxl":
                    replyBuilder = new EmbedBuilder()
                        .WithTitle("About the New 3DS XL")
                        .WithDescription("__Pros:__\n" +
                        "- Best battery life of all the 3DS models\n" +
                        "- 3D slider locks into the off position\n" +
                        "- Has special edition releases\n" +
                        "- Smoother edges around the console, causing less discomfort than the Original 3DS’s sharp edges\n" +
                        "- The hinge, along with the New 3DS, are the most robust of all the models\n" +
                        "- Optional 3D effect on the top screen\n" +
                        "- Includes stereo speakers\n" +
                        "- Is louder than the 3DS XL and 2DS, and the same volume as the other models\n\n" +
                        "__Neutral:__\n" +
                        "- Bigger than the Original 3DS, with 90% larger screens; good for big hands but not for smaller hands\n" +
                        "- Large, non-retractable plastic stylus\n" +
                        "- There is a slim chance when buying used that an Ambassador Certificate will be included\n" +
                        "- Cover plates have a gloss finish as opposed to a matte one; this means the console looks shiny but gets easily marked by fingerprints\n" +
                        "- Coloured letters on the A, B, X, Y buttons\n" +
                        "- Slightly lighter than the 3DS XL, but heavier than the 2DS and non-XL models\n" +
                        "- Supports a microSD card\n\n" +
                        "__Cons:__\n" +
                        "- Most expensive 3DS model in most regions\n" +
                        "- Lowest pixel density along with the 3DS XL, as it has the largest screen size and the pixels have been enlarged the most\n" +
                        "- Backplate needs to be removed to access the microSD card\n\n" +
                        "Check `?n3ds` to see the differences between the New and \"Old\" 3DS models.");
                    break;
                case "n2dsxl":
                case "new2dsxl":
                    replyBuilder = new EmbedBuilder()
                        .WithTitle("About the New 2DS XL")
                        .WithDescription("__Pros:__\n" +
                        "- Cheapest XL model\n" +
                        "- Has special edition releases\n" +
                        "- Smoother edges around the console, causing less discomfort than the Original 3DS’s sharp edges\n" +
                        "- Includes stereo speakers\n" +
                        "- Easy microSD card access\n\n" +
                        "__Neutral:__\n" +
                        "- Bigger than the Original 3DS, with 90% larger screens; good for big hands but not for smaller hands\n" +
                        "- Cover plates have a matte finished, as opposed to a gloss one; this means the console does not look shiny and is prone to scratching but also doesn’t get as easily marked by fingerprints\n" +
                        "- Launch editions feature bold colour schemes and a textured outer upper surface\n" +
                        "- Slightly smaller than the New 3DS XL, weighing the same as the 2DS (9.2oz / 260g)\n" +
                        "- Supports a microSD card\n\n" +
                        "__Cons:__\n" +
                        "- Higher rates of both FCRAM and NAND failure\n" +
                        "- No 3D feature\n" +
                        "- Has the lowest pixel density along with the 3DS XL and New 3DS XL, as it has the largest screen size and the pixels have been enlarged the most\n" +
                        "- Hinge is prone to snapping\n" +
                        "- Poor build quality\n" +
                        "- Widely considered to be the hardest model to repair\n" +
                        "- Does not support the charging cradle\n" +
                        "- Light bleeds through the shell on the white and orange edition\n" +
                        "- Shortest battery life of the New models\n" +
                        "- Shortest stylus out of all models\n" +
                        "- Speakers placed where your hand goes\n\n" +
                        "Check `?n3ds` to see the differences between the New and \"Old\" 3DS models.");
                    break;
                default:
                    replyBuilder = new EmbedBuilder()
                        .WithTitle("About the models")
                        .WithDescription("With `?model` you can check the features of each model!\n" +
                        "Type `?model <3ds/3dsxl/2ds/n3ds/n3dsxl/n2dsxl` to get more information about a specific model.\n" +
                        "Type `?n3ds` to see the differences between New and \"Old\" models.");
                    break;
            }


            await RespondToInfoCommand(replyBuilder);
        }

        private async Task HandleN2DSXLCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle("About the New 2DS XL")
                .WithDescription("We don't recommend buying the New 2DS XL for a multitude of reasons:\n" +
                "- Higher rate of FCRAM failure\n" +
                "- Higher rate of NAND failure\n" +
                "- Hinge is prone to snapping\n" +
                "- Difficult to repair (e.g battery glued in place)\n" +
                "- Poor build quality\n\n" +
                "We are of course not saying to get rid of it if you already own one, but if you are in the market for a new 3DS it's best to avoid the n2DSXL for the reasons above.");

            await RespondToInfoCommand(replyBuilder);
        }

        private async Task HandleN2DSXLButGoodCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle("About the New 2DS XL")
                .WithDescription("the n2dsxl fucking sucks throw yours away set it on fire and shove it u-")
                .WithFooter("This message was brought you by: spacecaptainjeice");

            await RespondToInfoCommand(replyBuilder);
        }

        private async Task Handle2DSCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle("About the 2DS")
                .WithDescription("The original 2DS is a good budget-friendly way to enter the 3DS ecosystem for the following reasons:\n" +
                "+ Durable non-hinged design avoids the weakness of the hinges in other members of the line\n" +
                "+ Considered by many to be the most comfortable system to hold in the 3DS line\n" +
                "+ Low cost of entry to the 3DS game library\n" +
                "+ Easy to repair due to the lack of a hinge\n\n" +
                "There are some downsides/complaints about the system, though:\n" +
                "- No stereo without using headphones\n" +
                "- Less portable\n" +
                "- No 3D capabilities\n\n" +
                "Despite its downsides, the original 2DS is still the most affordable way to enter the DS/3DS family while still using original hardware, and we recommend one if you're on a tighter budget.");

            await RespondToInfoCommand(replyBuilder);
        }

        private async Task HandleCleanintyCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle("About soap/cleaninty")
                .WithDescription("https://wiki.hacks.guide/wiki/3DS:Cleaninty");

            await RespondToInfoCommand(replyBuilder);
        }

        private async Task HandleSoapButGoodCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle("About doing a soap transfer")
                .WithDescription("**Step 1**: Pick up a bar of soap (liquid soap may work but ymmv)\n" +
                "**Step 2**: Put the soap in your other hand\n\n" +
                "Congratulations! You did a soap transfer.");

            await RespondToInfoCommand(replyBuilder);
        }

        private async Task HandleSoapButBadCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle("About doing a soap transfer")
                .WithDescription("**Step 1**: Pick up a bar of soap (liquid soap may work but ymmv)\n" +
                "**Step 2**: Oh no! You dropped the soap.\n\n" +
                "Watch your back!");

            await RespondToInfoCommand(replyBuilder);
        }

        private async Task HandleMkeyCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle("About mkey")
                .WithDescription("Use mkey to unlock parental controls on your device:\n" +
                "https://mkey.nintendohomebrew.com/");

            await RespondToInfoCommand(replyBuilder);
        }

        private async Task HandleHwtCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle("About Hardware Test")
                .WithDescription("Hardware Test is a piece of software that lets you test the hardware in your console:\n" +
                "https://wiki.hacks.guide/wiki/3DS:Hardware_test");

            await RespondToInfoCommand(replyBuilder);
        }

        private async Task HandleDumpingCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle("About Dumping")
                .WithDescription("Make a backup of your digital or cartridge games using this guide:\n" +
                "https://3ds.hacks.guide/dumping-titles-and-game-cartridges.html");

            await RespondToInfoCommand(replyBuilder);
        }

        private async Task HandleFinalizingCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle("Finalizing Setup")
                .WithDescription("https://3ds.hacks.guide/finalizing-setup.html");

            await RespondToInfoCommand(replyBuilder);
        }
        private async Task HandleCorruptCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle("About fixing corrupted games")
                .WithDescription("https://wiki.hacks.guide/wiki/3DS:Fixing_corrupted_games");

            await RespondToInfoCommand(replyBuilder);
        }

        private async Task HandleBlackScreenCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle("About BSU")
                .WithDescription("https://wiki.hacks.guide/wiki/3DS:Black_screen_unbrick");

            await RespondToInfoCommand(replyBuilder);
        }
        private async Task HandleDSModeUnbrickCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle("About DSMU")
                .WithDescription("https://wiki.hacks.guide/wiki/3DS:DS_mode_unbrick");

            await RespondToInfoCommand(replyBuilder);
        }

        private async Task HandleRestoreUpdateCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle("About Restoring/Updating CFW")
                .WithDescription("https://3ds.hacks.guide/restoring-updating-cfw.html");

            await RespondToInfoCommand(replyBuilder);
        }

        private async Task HandleLumaCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle("About Luma")
                .WithDescription("Latest: https://github.com/LumaTeam/Luma3DS/releases/latest\n" +
                "v7.1: https://github.com/LumaTeam/Luma3DS/releases/tag/v7.1\n" +
                "v7.0.5: https://github.com/LumaTeam/Luma3DS/releases/tag/v7.0.5");

            await RespondToInfoCommand(replyBuilder);
        }

        private async Task HandleModelsCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle("About 3DS Models")
                .WithDescription("https://reddit.com/r/3DS/w/3DSvsxl");
            await RespondToInfoCommand(replyBuilder);
        }

        private async Task HandleCtrTransferCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle("About doing a CTR transfer")
                .WithDescription("https://3ds.hacks.guide/ctrtransfer.html");
            await RespondToInfoCommand(replyBuilder);
        }
        
        private async Task HandleManualCTRTransferCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle("About doing a manual CTR transfer")
                .WithDescription("https://wiki.hacks.guide/wiki/3DS:CTRTransfer/Manual");
            await RespondToInfoCommand(replyBuilder);
        }

        private async Task HandleMovableCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle("About doing a Movable moveover")
                .WithDescription("https://wiki.hacks.guide/wiki/3DS:Movable_Moveover");
            await RespondToInfoCommand(replyBuilder);
        }

        private async Task HandleMissingTitlesCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle("About fixing missing titles")
                .WithDescription("https://wiki.hacks.guide/wiki/3DS:Missing_Titles");
            await RespondToInfoCommand(replyBuilder);
        }

        private async Task HandleTitleFixerCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle("About fixing titles")
                .WithDescription("https://wiki.hacks.guide/wiki/3DS:Gm9-title-fixer");
            await RespondToInfoCommand(replyBuilder);
        }

        private async Task HandleCTRCheckCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle("About doing a CTRCheck")
                .WithDescription("https://wiki.hacks.guide/wiki/3DS:Ctrcheck");
            await RespondToInfoCommand(replyBuilder);
        }

        private async Task HandleThingsCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle("About things to do")
                .WithDescription("https://wiki.hacks.guide/wiki/3DS:Things_to_do");
            await RespondToInfoCommand(replyBuilder);
        }

        private async Task HandleMultipleID0Command()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle("About multiple ID0s")
                .WithDescription("https://wiki.hacks.guide/wiki/3DS:Troubleshooting/multiple_ID0");
            await RespondToInfoCommand(replyBuilder);
        }

        private async Task HandleMultipleID1Command()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle("About multiple ID1s")
                .WithDescription("https://wiki.hacks.guide/wiki/3DS:Troubleshooting/multiple_ID1");
            await RespondToInfoCommand(replyBuilder);
        }

        private async Task HandleNTRBootCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle("About NTRBoot")
                .WithDescription("https://3ds.hacks.guide/ntrboot.html");
            await RespondToInfoCommand(replyBuilder);
        }

        private async Task HandleIntegrityCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle("About SD sard integrity")
                .WithDescription("https://wiki.hacks.guide/wiki/Checking_SD_card_integrity");
            await RespondToInfoCommand(replyBuilder);
        }

        private async Task HandleValidriveCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle("About Validrive")
                .WithDescription("https://www.grc.com/validrive.htm");
            await RespondToInfoCommand(replyBuilder);
        }

        private async Task HandleUninstallAppsCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle("About uninstalling software")
                .WithDescription("https://wiki.hacks.guide/wiki/3DS:Uninstalling_software");
            await RespondToInfoCommand(replyBuilder);
        }

        private async Task HandleFTPCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle("About FTP")
                .WithDescription("https://wiki.hacks.guide/wiki/3DS:FTP");
            await RespondToInfoCommand(replyBuilder);
        }

        private async Task HandleEssentialCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle("About dumping essential files")
                .WithDescription("https://wiki.hacks.guide/wiki/3DS:3ds_essential_dumper");
            await RespondToInfoCommand(replyBuilder);
        }

        private async Task HandleBackupCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle("About doing backups")
                .WithDescription("https://3ds.hacks.guide/godmode9-usage.html#creating-a-nand-backup\nhttps://3ds.hacks.guide/godmode9-usage.html#restoring-a-nand-backup");
            await RespondToInfoCommand(replyBuilder);
        }

        private async Task HandleNNIDCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle("About removing an NNID")
                .WithDescription("https://3ds.hacks.guide/godmode9-usage.html#removing-an-nnid-without-formatting-your-console");
            await RespondToInfoCommand(replyBuilder);
        }

        private async Task HandleLocaleCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle("About setting locales")
                .WithDescription("Setting locales: https://wiki.hacks.guide/wiki/3DS:Setting_game_locales\n" +
                "Extended locale setting: https://wiki.hacks.guide/wiki/3DS:Setting_game_locales/Extended_locale_setting");
            await RespondToInfoCommand(replyBuilder);
        }

        private async Task HandleFaketikCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle("About faketik")
                .WithDescription("https://wiki.hacks.guide/wiki/3DS:Faketik");
            await RespondToInfoCommand(replyBuilder);
        }

        private async Task HandleA9LHCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle("About moving from A9LH to B9S")
                .WithDescription(" https://3ds.hacks.guide/a9lh-to-b9s.html");
            await RespondToInfoCommand(replyBuilder);
        }

        private async Task HandleUpdatingB9SCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle("About updating B9S")
                .WithDescription("https://3ds.hacks.guide/updating-b9s.html");
            await RespondToInfoCommand(replyBuilder);
        }

        private async Task HandleLumatoB9SCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle("About moving from Luma3DS to B9S")
                .WithDescription("https://wiki.hacks.guide/wiki/3DS:Luma3DS_to_boot9strap");
            await RespondToInfoCommand(replyBuilder);
        }

        private async Task HandleStealthLumaCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle("About StealthLuma")
                .WithDescription("https://wiki.hacks.guide/wiki/3DS:Alternate_Exploits/Installing_boot9strap_(Stealth_Luma3DS)");
            await RespondToInfoCommand(replyBuilder);
        }

        private async Task Handle3DSBankCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle("About 3DSBank")
                .WithDescription("https://wiki.hacks.guide/wiki/3DS:3DSBank");
            await RespondToInfoCommand(replyBuilder);
        }

        private async Task HandleBareMetalButtonTesterCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle("About BMBT3DS")
                .WithDescription("https://wiki.hacks.guide/wiki/3DS:Bmbt3DS");
            await RespondToInfoCommand(replyBuilder);
        }

        private async Task HandlePretendoSupportCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle("About Pretendo Supported Games")
                .WithDescription("https://games.pretendo.zip/");
            await RespondToInfoCommand(replyBuilder);
        }

        private async Task Handle3DeyellowerCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle("About 3Deyellower")
                .WithDescription("https://github.com/ManiacOfGitHub/3Deyellower");
            await RespondToInfoCommand(replyBuilder);
        }

        private async Task HandleRebuildCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle("About Rebuilding Title Database")
                .WithDescription("https://wiki.hacks.guide/wiki/3DS:Rebuild_Title_Database");
            await RespondToInfoCommand(replyBuilder);
        }

        private async Task HandleUninstallCFWCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle("About Uninstalling CFW")
                .WithDescription("https://3ds.hacks.guide/uninstall-cfw.html");
            await RespondToInfoCommand(replyBuilder);
        }

        private async Task HandleGatekeeperCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle("Opening Unsigned Apps on MacOS")
                .WithDescription("https://wiki.hacks.guide/wiki/Gatekeeper");
            await RespondToInfoCommand(replyBuilder);
        }

        private async Task HandleWirelessStreamingCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle("About Wireless Streaming")
                .WithDescription("https://wiki.hacks.guide/wiki/3DS:Wireless_streaming");
            await RespondToInfoCommand(replyBuilder);
        }

        private async Task HandleJumpStartCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle("About jumpstarting batteries")
                .WithDescription("https://hardware.hacks.guide/wiki/Guides/Batteries");
            await RespondToInfoCommand(replyBuilder);
        }

        private async Task HandleCustomKeyboardCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle("About installing a custom keyboard")
                .WithDescription("https://wiki.hacks.guide/wiki/3DS:Custom_Keyboard");
            await RespondToInfoCommand(replyBuilder);
        }

        private async Task HandleKeyboardUnbrickCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle("Keyboard Unbrick")
                .WithDescription("https://wiki.hacks.guide/wiki/3DS:Keyboard_Unbrick");
            await RespondToInfoCommand(replyBuilder);
        }
        private async Task HandleNHCommand()
        {
            var msg = _message;

            string message = "We have loads of knowledgeable people lurking in this server; if you get lost trying to help someone with an issue you aren't up to solving, " +
                "maybe wait until someone with more expirence comes around to help! But if the problem is above all our heads or needs immediate attention, here is a link to the " +
                "Nintendo Homebrew Discord:\n" +
                "https://discord.gg/nintendohomebrew";

            if (_userMessage.Reference != null)
            {
                await _message.DeleteAsync();
                await _userMessage.ReferencedMessage.ReplyAsync(message);
            }
            else
            {
                await _userMessage.ReplyAsync(message);
            }
        }

        private async Task HandleDSICommand()
        {
            var msg = _message;

            string message = "DSI Mode Hacking's server:\n" +
            "https://discord.gg/fCzqcWteC4";

            if (_userMessage.Reference != null)
            {
                await _message.DeleteAsync();
                await _userMessage.ReferencedMessage.ReplyAsync(message);
            }
            else
            {
                await _userMessage.ReplyAsync(message);
            } 
        }

        private async Task HandleLinksCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle("List of helpful links")
                .WithDescription("Here is a list of useful links:\n\n" +
                "`?3deyellower ?yellow`\n" +
                "https://github.com/ManiacOfGitHub/3Deyellower\n\n" +
                "`?3dsbank`\n" +
                "https://wiki.hacks.guide/wiki/3DS:3DSBank\n\n" +
                "`?a9lhtob9s ?atob`\n" +
                "https://3ds.hacks.guide/a9lh-to-b9s.html\n\n" +
                "`?b9s`\n" +
                "https://3ds.hacks.guide/updating-b9s.html\n\n" +
                "`?backup`\n" +
                "https://3ds.hacks.guide/godmode9-usage.html#creating-a-nand-backup\n" +
                "https://3ds.hacks.guide/godmode9-usage.html#restoring-a-nand-backup\n\n" +
                "`?bmbt`\n" +
                "https://wiki.hacks.guide/wiki/3DS:Bmbt3DS\n\n" +
                "`?bsu`\n" +
                "https://wiki.hacks.guide/wiki/3DS:Black_screen_unbrick\n\n" +
                "`?corrupt ?fixer ?fcg`\n" +
                "https://wiki.hacks.guide/wiki/3DS:Fixing_corrupted_games\n\n" +
                "`?ctrcheck`\n" +
                "https://wiki.hacks.guide/wiki/3DS:Ctrcheck\n\n" +
                "`?ctrtransfer`\n" +
                "https://3ds.hacks.guide/ctrtransfer.html\n\n" +
                "`?customkeyboard ?customkey`\n" +
                "https://wiki.hacks.guide/wiki/3DS:Custom_Keyboard\n\n" +
                "`?dsmu`\n" +
                "https://wiki.hacks.guide/wiki/3DS:DS_mode_unbrick\n\n" +
                "`?dump ?dumping`\n" +
                "https://3ds.hacks.guide/dumping-titles-and-game-cartridges.html\n\n" +
                "`?essential ?essentialdumper`\n" +
                "https://wiki.hacks.guide/wiki/3DS:3ds_essential_dumper\n\n" +
                "`?faketik`\n" +
                "https://wiki.hacks.guide/wiki/3DS:Faketik\n\n" +
                "`?finalising ?finalise`\n" +
                "https://3ds.hacks.guide/finalizing-setup.html\n\n" +
                "`?ftp ?ftpd`\n" +
                "https://wiki.hacks.guide/wiki/3DS:FTP\n\n" +
                "`?gatekeeper ?unsignedfile ?unsignedapp`\n" +
                "https://wiki.hacks.guide/wiki/Gatekeeper\n\n" +
                "`?hardwaretest ?hwt ?hwtest`\n" +
                "https://wiki.hacks.guide/wiki/3DS:Hardware_test\n\n" +
                "`?integrity ?checksd`\n" +
                "https://wiki.hacks.guide/wiki/Checking_SD_card_integrity\n\n" +
                "`?jumpstart`\n" +
                "https://hardware.hacks.guide/wiki/Guides/Batteries\n\n" +
                "`?keyboardunbrick ?keyunbrick`\n" +
                "https://wiki.hacks.guide/wiki/3DS:Keyboard_Unbrick\n\n" +
                "`?locale ?extendedlocale`\n" +
                "https://wiki.hacks.guide/wiki/3DS:Setting_game_locales\n" +
                "https://wiki.hacks.guide/wiki/3DS:Setting_game_locales/Extended_locale_setting\n\n" +
                "`?lumatob9s ?ltob`\n" +
                "https://wiki.hacks.guide/wiki/3DS:Luma3DS_to_boot9strap\n\n" +
                "`?luma`\n" +
                "https://github.com/LumaTeam/Luma3DS/releases/latest\n" +
                "https://github.com/LumaTeam/Luma3DS/releases/tag/v7.1\n" +
                "https://github.com/LumaTeam/Luma3DS/releases/tag/v7.0.5\n\n" +
                "`?manualctrtransfer ?manualctrt ?mctrt`\n" +
                "https://wiki.hacks.guide/wiki/3DS:CTRTransfer/Manual\n\n" +
                "`?mid0`\n" +
                "https://wiki.hacks.guide/wiki/3DS:Troubleshooting/multiple_ID0\n\n" +
                "`?mid1`\n" +
                "https://wiki.hacks.guide/wiki/3DS:Troubleshooting/multiple_ID1\n\n" +
                "`?missing ?missingtitles`\n" +
                "https://wiki.hacks.guide/wiki/3DS:Missing_Titles\n\n" +
                "`?mkey`\n" +
                "https://mkey.nintendohomebrew.com/\n\n" +
                "`?movable`\n" +
                "https://wiki.hacks.guide/wiki/3DS:Movable_Moveover\n\n" +
                "`?nnid ?nnidunlink ?unlinknnid`\n" +
                "https://3ds.hacks.guide/godmode9-usage.html#removing-an-nnid-without-formatting-your-console\n\n" +
                "`?ntrboot`\n" +
                "https://3ds.hacks.guide/ntrboot.html\n\n" +
                "`?pretendosupport`\n" +
                "https://games.pretendo.zip/\n\n" +
                "`?rebuild ?rebuilddb`\n" +
                "https://wiki.hacks.guide/wiki/3DS:Rebuild_Title_Database\n\n" +
                "`?restore ?update`\n" +
                "https://3ds.hacks.guide/restoring-updating-cfw.html\n\n" +
                "`?soap ?cleaninty`\n" +
                "https://wiki.hacks.guide/wiki/3DS:Cleaninty\n\n" +
                "`?stealth ?stealthluma`\n" +
                "https://wiki.hacks.guide/wiki/3DS:Alternate_Exploits/Installing_boot9strap_(Stealth_Luma3DS)\n\n" +
                "`?things ?ttd`\n" +
                "https://wiki.hacks.guide/wiki/3DS:Things_to_do\n\n" +
                "`?titlefixer`\n" +
                "https://wiki.hacks.guide/wiki/3DS:Gm9-title-fixer\n\n" +
                "`?uninstallcfw`\n" +
                "https://3ds.hacks.guide/uninstall-cfw.html\n\n" +
                "`?uninstall`\n" +
                "https://wiki.hacks.guide/wiki/3DS:Uninstalling_software\n\n" +
                "`?validrive ?fakesd`\n" +
                "https://www.grc.com/validrive.htm\n\n" +
                "`?wirelessstreaming ?wireless`\n" +
                "wiki.hacks.guide/wiki/3DS:Wireless_streaming\n\n" +
                "`?links`\n" +
                "You're looking at it right now dummy.");

            await RespondToInfoCommand(replyBuilder);
        }

        private async Task HandleDiscordCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithImageUrl($"https://vendell.online/img/3ds_discord.gif");

            await RespondToInfoCommand(replyBuilder);

        }


        private async Task HandleCatCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle($"Heres your random cat {_message.Author.Username}!")
                .WithImageUrl($"{Cat.GetRandomCat().url}")
                .WithFooter("Powered by cataas.com");

            if (isSlashCommand) await RespondToSlashCommand(replyBuilder);
            else await RespondToTextCommand(replyBuilder);
        }

        private async Task HandleDogCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle($"Heres your random dog {_message.Author.Username}!")
                .WithImageUrl($"{Dog.GetRandomDog().message}")
                .WithFooter("Powered by dog.ceo");

            if (isSlashCommand) await RespondToSlashCommand(replyBuilder);
            else await RespondToTextCommand(replyBuilder);
        }

        private async Task HandleOtterCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle($"Heres your random otter {_message.Author.Username}!")
                .WithImageUrl($"https://vendell.online/img/otter/{Otter.GetRandomOtter()}")
                .WithFooter("Powered by vendell :)");

            if (isSlashCommand) await RespondToSlashCommand(replyBuilder);
            else await RespondToTextCommand(replyBuilder);
        }

        private async Task HandleBirdCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle($"Heres your random bird {_message.Author.Username}!")
                .WithImageUrl($"{Bird.GetRandomBird().image}")
                .WithFooter("Powered by some-random-api.com");

            if (isSlashCommand) await RespondToSlashCommand(replyBuilder);
            else await RespondToTextCommand(replyBuilder);

        }

        private async Task HandleIdiotCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithTitle($"{_message.Author.Username} is an idiot!")
                .WithImageUrl($"https://cdn.discordapp.com/attachments/1227707463340523590/1363979968387874867/image.png")
                .WithFooter("hahahahahahahahahahaha");

            if (isSlashCommand) await RespondToSlashCommand(replyBuilder);
            else await RespondToTextCommand(replyBuilder);
        }

        private async Task HandleFishCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithImageUrl($"https://vendell.online/img/windowsme.jpg");

            if (isSlashCommand) await RespondToSlashCommand(replyBuilder);
            else await RespondToTextCommand(replyBuilder);
        }

        private async Task HandleLFGCommand(string game)
        {
            if (_user == null) return;
            if (_user.IsBot) return;

            if (_user.Id == 1308530906864156753)
            {
                EmbedBuilder noPermissionBuilder = new EmbedBuilder()
                    .WithAuthor($"{_user.Username} [{_user.Id}]", _user.GetAvatarUrl() ?? _user.GetDefaultAvatarUrl())
                    .WithTitle("__No permission!__")
                    .WithDescription($"You do not have access to the command `?lfg`")
                    .WithColor(Color.Red);

                await _userMessage.ReplyAsync(embed: noPermissionBuilder.Build());
                
                return;
            }

            int gameIndex;

            switch (game)
            {
                case "pokemon":
                    gameIndex = 0;
                    break;
                case "mk7":
                case "mariokart":
                case "mario":
                    gameIndex = 1;
                    break;
                case "smash":
                    gameIndex = 2;
                    break;
                case "luigi":
                case "luigis":
                case "luigi's":
                    gameIndex = 3;
                    break;
                case "triforce":
                case "zelda":
                    gameIndex = 4;
                    break;
                case "animal":
                    gameIndex = 5;
                    break;
                default:
                    gameIndex = 6;
                    break;
            }

            /*
             * 0 = pokemon
             * 1 = mk7
             * 2 = smash
             * 3 = luigi
             * 4 = triforce
             * 5 = animal crossing (queen isabelle my beloved <33 love you bbygurl)
            */

            ulong[] roleIDs = [756566156126453787, 756566313257664543, 756566455415341199, 1469110894918111394, 1281348039172165768, 1203448083837485066];
            ulong[] fanaticRoles = [1470172991227691200, 1468863370626334805, 1470173152813383831, 1470173269477822494, 1470173268206948508, 1470173404350120048];

            if (gameIndex == 6)
            {
                string responseString = "";

                int itemIndex = 0;
                foreach (var item in lastPingMessage)
                {
                    try
                    {
                        var timestamp = lastPingMessage[itemIndex].Timestamp;

                        responseString += $"The last time <@&{roleIDs[itemIndex]}> was pinged was <t:{timestamp.ToUnixTimeSeconds()}:R> on <t:{timestamp.ToUnixTimeSeconds()}:f>.\n";
                    }
                    catch (NullReferenceException e)
                    {
                        responseString += $"<@&{roleIDs[itemIndex]}> has not been pinged since I have been restarted!\n";
                    }

                    itemIndex++;
                }

                EmbedBuilder embedBuilder = new EmbedBuilder()
                    .WithTitle("Here are all the current cooldowns!")
                    .WithDescription(responseString)
                    .WithColor(Color.Orange);

                await _userMessage.ReplyAsync(embed: embedBuilder.Build());

                return;
            }

            if (lastPingMessage[gameIndex] == null)
            {

                lastPingMessage[gameIndex] = await _userMessage.ReplyAsync($"<@&{roleIDs[gameIndex]}> {_guild.GetUser(_user.Id).DisplayName} wants to play!");
            }
            else
            {
                var timestamp = lastPingMessage[gameIndex].Timestamp;

                if (DateTime.Compare(DateTime.Now.AddDays(-1), timestamp.DateTime) > 0)
                {
                    lastPingMessage[gameIndex] = await _userMessage.ReplyAsync($"<@&{roleIDs[gameIndex]}> {_guild.GetUser(_user.Id).DisplayName} wants to play!");
                }
                else
                {
                    EmbedBuilder embedBuilder = new EmbedBuilder()
                        .WithTitle("Too soon!")
                        .WithDescription($"The last time <@&{roleIDs[gameIndex]}> was pinged was <t:{timestamp.ToUnixTimeSeconds()}:R> on <t:{timestamp.ToUnixTimeSeconds()}:f>.\nPlease wait until 24 hours have passed or ping <@&{fanaticRoles[gameIndex]}>.")
                        .WithColor(Color.Red);

                    await _userMessage.ReplyAsync(embed: embedBuilder.Build());
                }
            }
        }

        private async Task HandleFurryCommand()
        {
            Random rnd = new Random();
            int gayness = rnd.Next(100);

            switch (_message.Author.Id)
            {
                case 651879661080674316:
                    gayness = 2147483647;
                    break;
                case 786331727438151681:
                    gayness = 100;
                    break;
                case 177732626424135680:
                    gayness = 100;
                    break;
                case 715628573632757801:
                    gayness = 100;
                    break;
                case 935249440707579954:
                    gayness = 80;
                    break;
                default:
                    break;
            }

            var replyBuilder = new EmbedBuilder()
                .WithTitle($"The furry'o meter!")
                .WithDescription($"{_message.Author.GlobalName} is {gayness}% furry.")
                .WithColor(Color.LightOrange);

            if (isSlashCommand) await RespondToSlashCommand(replyBuilder);
            else await RespondToTextCommand(replyBuilder);
        }

        private async Task HandleGayCommand()
        {
            Random rnd = new Random();
            int gayness = rnd.Next(100);

            switch (_message.Author.Id)
            {
                case 651879661080674316:
                    gayness = 100;
                    break;
                case 786331727438151681:
                    gayness = 100;
                    break;
                case 177732626424135680:
                    gayness = 50;
                    break;
                case 715628573632757801:
                    gayness = 100;
                    break;
                case 935249440707579954:
                    gayness = 90;
                    break;
                default:
                    break;
            }

            var replyBuilder = new EmbedBuilder()
                .WithTitle($"The gay'o meter!")
                .WithDescription($"{_message.Author.GlobalName} is {gayness}% gay.")
                .WithColor(Color.LightOrange);

            if (isSlashCommand) await RespondToSlashCommand(replyBuilder);
            else await RespondToTextCommand(replyBuilder);

        }

        private async Task Handle8BallCommand()
        {
            string[] responses = ["It is certain", "It is decidedly so", "Without a doubt", "You may rely on it", "As I see it, yes", "Yes definitely", "Most likely", "Outlook good", "Yes", "Signs point to yes", "Reply hazy, try again", "Ask again later", "Better not tell you now", "Cannot predict now", "Concentrate and ask again", "Don’t count on it", "My reply is no", "My sources say no", "Very doubtful", "Outlook not so good"];
            Discord.Color color = Color.Default;

            Random rnd = new Random();
            int num = rnd.Next(responses.Length);

            if (num <= 9) color = Color.Green;
            if (num > 9 && num <= 15) color = Color.Orange;
            if (num > 15) color = Color.Red;


            var replyBuilder = new EmbedBuilder()
                .WithTitle($":8ball: Heres your answer {_message.Author.Username}:")
                .WithDescription($"{responses[num]}")
                .WithColor(color);

            if (isSlashCommand) await RespondToSlashCommand(replyBuilder);
            else await RespondToTextCommand(replyBuilder);
        }

        private async Task HandleAboutCommand()
        {
            var attribute = Assembly.GetExecutingAssembly().GetCustomAttribute<BuildDateAttribute>();
            DateTime buildTime = attribute?.DateTime ?? default;

            PunishmentFileRoot punishments = PunishmentFileRoot.GetPunishments();
            ModMailTicketFileRoot modmails = ModMailTicketFileRoot.GetModMailTickets();

            DateTime startTime = System.Diagnostics.Process.GetCurrentProcess().StartTime;
            TimeSpan uptime = (DateTime.Now - startTime) / TimeSpan.TicksPerSecond * TimeSpan.TicksPerSecond;

            int counter = 0;

            foreach (Punishment item in punishments.punishmentList)
            {
                if (item.targetID == 1267418843337199661) counter++;
            }

            var replyBuilder = new EmbedBuilder()
                .WithTitle($"About me!")
                .WithDescription($"Hey! I'm **Inet-Kun**, a custom bot developed by **Vendell** for the **r/3DS** discord server. Here's a few things about me!\n" +
                $"I'm written in **C# .NET 8.0** using **Discord.Net v3.20.2**.\n" +
                $"Currently running on **{RuntimeInformation.OSDescription}**\n\n" +
                $":octagonal_sign: Total Punishments: **{punishments.punishmentIndex}**\n" +
                $":envelope: Total Modmails: **{modmails.modmailIndex}**\n" +
                $":no_entry: My punishments: **{counter}**\n\n" +
                $":tools: Built on **{buildTime}**\n" +
                $":clock1: Process uptime: **{uptime}**\n" +
                $":zap: Server current power usage: **{PowerUsage.GetPowerUsage().StatusSNS.ENERGY.Power}W**\n" +
                $":page_facing_up: Lines of code: **~7500**")
                .WithFooter("Thank you for using! <3");

            if (isSlashCommand) await RespondToSlashCommand(replyBuilder);
            else await RespondToTextCommand(replyBuilder);
        }

        private async Task HandleAboutButGoodCommand()
        {
            var replyBuilder = new EmbedBuilder()
                .WithImageUrl("https://cdn.discordapp.com/attachments/248506824129642503/1569473311765831831/image0.jpg");

            if (isSlashCommand) await RespondToSlashCommand(replyBuilder);
            else await RespondToTextCommand(replyBuilder);
        }

        private async Task HandlePretendoStatusCommand()
        {
            PretendoStatus pretendoStatus = PretendoStatus.GetStatus();

            var replyBuilder = new EmbedBuilder()
                .WithTitle($"Pretendo Status")
                .WithDescription($"Status for the main Pretendo services!\n" +
                $"Check https://status.pretendo.network for the full list.\n\n" +
                $"Pretendo Website: {getStatusEmoji(pretendoStatus.websiteHealthy)}\n" +
                $"Community Forum: {getStatusEmoji(pretendoStatus.forumHealthy)}\n" +
                $"Account Service: {getStatusEmoji(pretendoStatus.accountHealthy)}\n\n" +
                $"Archiverse: {getStatusEmoji(pretendoStatus.archiverseHealthy)}\n" +
                $"BOSS: {getStatusEmoji(pretendoStatus.BOSSHealthy)}\n" +
                $"Juxtaposition: {getStatusEmoji(pretendoStatus.juxtapositionHealthy)}")
                .WithColor(Color.Purple)
                .WithFooter("Thank you Pretendo!");

            if (isSlashCommand) await RespondToSlashCommand(replyBuilder);
            else await RespondToTextCommand(replyBuilder);
        }

        public async Task HandleAuditLog(SocketAuditLogEntry logEntry, SocketGuild guild, DiscordSocketClient client)
        {
            if (logEntry.User.Id == 1244323092935872532)
            {
                return;
            }

            switch (logEntry.Action)
            {
                case ActionType.Ban:
                    await HandleBanAuditLog(logEntry, guild, client);
                    break;
                case ActionType.Kick:
                    await HandleKickAuditLog(logEntry, guild, client);
                    break;
                default:
                    break;
            }
        }

        private async Task HandleBanAuditLog(SocketAuditLogEntry logEntry, SocketGuild guild, DiscordSocketClient client)
        {
            SocketBanAuditLogData data = logEntry.Data as SocketBanAuditLogData;
            ulong bannedUserID = data.Target.Id;
            SocketUser bannedUser = await client.GetUserAsync(bannedUserID) as SocketUser;

            _modChannel = guild.GetTextChannel(modChannelID);

            //Create Punishment in DB and save
            PunishmentFileRoot punishments = PunishmentFileRoot.GetPunishments();
            punishments.punishmentIndex++;

            Punishment punishment = new();
            punishment.targetID = bannedUser.Id;
            punishment.type = Punishment.Type.BAN;
            punishment.reason = logEntry.Reason;
            punishment.duration = "N/A";
            punishment.modID = logEntry.User.Id;
            punishment.punishmentID = punishments.punishmentIndex;
            punishment.timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            punishment.active = true;

            //await target.BanAsync(0, $"{reason} #{punishment.punishmentID}");

            //Create Mod Log
            var responseBuilder = new EmbedBuilder()
                .WithAuthor($"{logEntry.User.Username} [{logEntry.User.Id}]", logEntry.User.GetAvatarUrl() ?? logEntry.User.GetDefaultAvatarUrl())
                .WithTitle("__Ban applied successfully__")
                .WithDescription($":white_check_mark: `{bannedUser.Username}` [{bannedUser.Id}] has been banned for __{logEntry.Reason}__")
                .WithColor(Color.Red)
                .WithCurrentTimestamp();

            //Create User DM
            var warnBuilder = new EmbedBuilder()
                .WithAuthor($"{guild.Name} [{guild.Id}]", guild.IconUrl)
                .WithTitle("**__Ooops...It looks like you've broken the rules of the server.__**")
                .WithDescription($"You have been banned for __{logEntry.Reason}__.")
                .AddField("Punishment ID", $"#{punishment.punishmentID}", true)
                .AddField("Punishent Type", "BAN", true)
                .AddField("Note", "If you disagree with the action taken, please visit [this link.](https://forms.gle/CMm8jPAxQCSoGYVY8)", false)
                .WithColor(Color.LightOrange)
                .WithImageUrl("https://cdn.discordapp.com/attachments/971110878638407764/1244388234981670995/lightOrange.jpg")
                .WithFooter("By joining /r/3DS, you agree that you have read our rules and that you will follow them.\r\nHowever, you have not, and this has led to a punishment.");

            //Send both
            punishment.notifMsgID = bannedUser.SendMessageAsync(embed: warnBuilder.Build()).Result.Id;
            await _modChannel.SendMessageAsync(embed: responseBuilder.Build());

            punishments.punishmentList.Add(punishment);

            await SavePunishment(punishments);
        }

        private async Task HandleKickAuditLog(SocketAuditLogEntry logEntry, SocketGuild guild, DiscordSocketClient client)
        {
            SocketKickAuditLogData data = logEntry.Data as SocketKickAuditLogData;
            ulong kickedUserID = data.Target.Id;
            IUser kickedUser = await client.GetUserAsync(kickedUserID);

            _modChannel = guild.GetTextChannel(modChannelID);

            //Create Punishment in DB
            PunishmentFileRoot punishments = PunishmentFileRoot.GetPunishments();
            punishments.punishmentIndex++;

            Punishment punishment = new();
            punishment.targetID = kickedUser.Id;
            punishment.type = Punishment.Type.KICK;
            punishment.reason = logEntry.Reason;
            punishment.duration = "N/A";
            punishment.modID = logEntry.User.Id;
            punishment.punishmentID = punishments.punishmentIndex;
            punishment.timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            punishment.active = true;

            //await guildUser.KickAsync($"{reason} #{punishment.punishmentID}");

            var responseBuilder = new EmbedBuilder()
                .WithAuthor($"{logEntry.User.Username} [{logEntry.User.Id}]", logEntry.User.GetAvatarUrl() ?? logEntry.User.GetDefaultAvatarUrl())
                .WithTitle("__Kick applied successfully__")
                .WithDescription($":white_check_mark: `{kickedUser.Username}` [{kickedUser.Id}] has been kicked for __{logEntry.Reason}__")
                .WithColor(Color.Orange)
                .WithCurrentTimestamp();

            //Create User DM
            var warnBuilder = new EmbedBuilder()
                .WithAuthor($"{guild.Name} [{guild.Id}]", guild.IconUrl)
                .WithTitle("**__Ooops...It looks like you've broken the rules of the server.__**")
                .WithDescription($"You have been kicked for __{logEntry.Reason}__.")
                .AddField("Punishment ID", $"#{punishment.punishmentID}", true)
                .AddField("Punishent Type", "KICK", true)
                .AddField("Note", "If you disagree with the action taken, please reply to this message to open a ModMail ticket.", false)
                .WithColor(Color.LightOrange)
                .WithImageUrl("https://cdn.discordapp.com/attachments/971110878638407764/1244388234981670995/lightOrange.jpg")
                .WithFooter("By joining /r/3DS, you agree that you have read our rules and that you will follow them.\r\nHowever, you have not, and this has led to a punishment.");

            //Send both and save notification message ID
            punishment.notifMsgID = kickedUser.SendMessageAsync(embed: warnBuilder.Build()).Result.Id;
            await _modChannel.SendMessageAsync(embed: responseBuilder.Build());

            //save punishment in DB
            punishments.punishmentList.Add(punishment);

            await SavePunishment(punishments);
        }

        public static string[] getTypeTexts(Punishment.Type type)
        {
            string[] strings = { "", "" };

            switch (type)
            {
                case Punishment.Type.WARN:
                    strings[0] = "Warn";
                    strings[1] = ":warning:";
                    break;
                case Punishment.Type.MUTE:
                    strings[0] = "Mute";
                    strings[1] = ":mute:";
                    break;
                case Punishment.Type.KICK:
                    strings[0] = "Kick";
                    strings[1] = ":boot:";
                    break;
                case Punishment.Type.BAN:
                    strings[0] = "Ban";
                    strings[1] = ":hammer:";
                    break;
                case Punishment.Type.NOHELP:
                    strings[0] = "Nohelp";
                    strings[1] = "<:weedpepe:335705076494761984>";
                    break;
            }

            return strings;
        }

        public static string getStatusEmoji(bool status)
        {
            switch (status)
            {
                case true:
                    return ":green_circle: **Online!**";
                case false:
                    return ":red_circle: **Offline...**";
                default:
                    break;
            }
        }


        public async Task GetModChannel(SocketGuild guild)
        {
            _modChannel = guild.GetTextChannel(modChannelID);
        }


        public async Task SavePunishment(PunishmentFileRoot punishments)
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                File.WriteAllText(string.Concat(Path.GetDirectoryName(System.Diagnostics.Process.GetCurrentProcess().MainModule.FileName), "\\punishments.json"), JsonConvert.SerializeObject(punishments, Newtonsoft.Json.Formatting.Indented));
            }
            else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
            {
                File.WriteAllText("/home/vendell/inet/punishments.json", JsonConvert.SerializeObject(punishments, Newtonsoft.Json.Formatting.Indented));
            }
        }

        private async Task SaveUser(UserFileRoot users)
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                File.WriteAllText(string.Concat(Path.GetDirectoryName(System.Diagnostics.Process.GetCurrentProcess().MainModule.FileName), "\\users.json"), JsonConvert.SerializeObject(users, Newtonsoft.Json.Formatting.Indented));
            }
            else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
            {
                File.WriteAllText("/home/vendell/inet/users.json", JsonConvert.SerializeObject(users, Newtonsoft.Json.Formatting.Indented));
            }
        }

        public async Task HandleUnknownCommand(string command)
        {

            var result = FuzzySharp.Process.ExtractOne(command, commands);

            string suggestion = "";

            if (result.Score > 75)
            {
                suggestion = $"\n:white_check_mark: Did you mean `{result.Value}`?";
            }

            var errorBuilder = new EmbedBuilder()
                .WithAuthor($"{_message.Author.Username} [{_message.Author.Id}]", _message.Author.GetAvatarUrl() ?? _message.Author.GetDefaultAvatarUrl())
                .WithTitle($"__Oops...I'm Not Familiar With That Command!__")
                .WithDescription($":prohibited: You've entered an unknown command! Try **?help**{suggestion}")
                .WithColor(Color.Red)
                .WithCurrentTimestamp();

            await RespondToTextCommand(errorBuilder);
        }
    }
}
