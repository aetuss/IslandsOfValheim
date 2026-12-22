namespace IslandsOfValheim
{
    // What every setting's text in F1 ends with (2.4.3, the user's: a player should know when a change takes effect, and
    // that some need the game restarted): when, and whose it is.
    static class Settings
    {
        internal const string Restart = "\n\nRESTART THE GAME after changing this: until then nothing changes.";
        internal const string Now = "\n\nTakes effect at once, no restart needed.";
        internal const string Server = "\nThe server's (or the host's) value counts for everyone; only an admin can change it in game.";
        internal const string Yours = "\nYour own setting: it changes nothing for the other players.";
        internal const string NewPlaces = "\n\nOnly counts when a world's places are chosen: a new world, the genloc command, or islets added to an existing world. Islets already in a world stay as they are.\nThe world's own server (or host) decides, by its own config file: in somebody else's world your value changes nothing.";
    }
}