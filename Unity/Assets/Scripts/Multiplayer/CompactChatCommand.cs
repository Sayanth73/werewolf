using System;
using Werewolf.Game;

namespace Werewolf.Multiplayer
{
    // Unity input syntax. Permission checks remain in LobbySession and the authority.
    public static class CompactChatCommand
    {
        public static bool TryParse(string input, ChatPermissions permission,
            out ChatChannel channel, out string message, out string feedback)
        {
            channel = ChatChannel.None; message = null; feedback = null;
            var text = (input ?? "").Trim();
            if (text.Length == 0) { feedback = "Écrivez un message."; return false; }
            if (text[0] == '/')
            {
                var split = text.IndexOf(' ');
                var command = (split < 0 ? text : text.Substring(0, split)).ToLowerInvariant();
                message = split < 0 ? "" : text.Substring(split + 1).Trim();
                switch (command)
                {
                    case "/village": channel = ChatChannel.Common; break;
                    case "/morts": channel = ChatChannel.Dead; break;
                    case "/loup": channel = ChatChannel.Wolves; break;
                    case "/couple": feedback = "Le canal Couple n’est pas encore disponible."; return false;
                    default: feedback = "Commande inconnue. Utilisez /village, /morts ou /loup."; return false;
                }
            }
            else
            {
                message = text;
                if (permission?.CanWrite(ChatChannel.Common) == true) channel = ChatChannel.Common;
                else if (permission?.CanWrite(ChatChannel.Dead) == true) channel = ChatChannel.Dead;
                else if (permission?.CanWrite(ChatChannel.Wolves) == true) channel = ChatChannel.Wolves;
            }
            if (channel == ChatChannel.None || permission?.CanWrite(channel) != true)
            { feedback = "Ce canal est fermé pendant cette phase."; return false; }
            if (!GameChat.TryNormalizeText(message, out var normalized))
            { feedback = GameChat.CountElements(message) > 240 ?
                "Raccourcissez votre message à 240 caractères." :
                "Saisissez un message de 1 à 240 caractères, sans caractères interdits.";
              return false; }
            message = normalized;
            return true;
        }
    }
}
