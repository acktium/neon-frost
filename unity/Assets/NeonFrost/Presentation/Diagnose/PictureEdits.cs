namespace NeonFrost.Presentation.Diagnose
{
    /// <summary>Nennt die Änderungen an den Inhalten, mit denen der Bildtest seltene Lagen sofort herstellt.</summary>
    public static class PictureEdits
    {
        public static ContentEdit Weather(string state)
        {
            return new ContentEdit("tuning/weather.json", "\"startState\": \"\\w+\"", "\"startState\": \"" + state + "\"");
        }

        /// <param name="season">Name aus seasonStarts: spring, summer oder autumn.</param>
        public static ContentEdit SeasonWeather(string season, string state)
        {
            return new ContentEdit("tuning/weather.json", "\"" + season + "\": \"\\w+\"", "\"" + season + "\": \"" + state + "\"");
        }

        /// <summary>Ohne Aufträge hat der Aufzug sofort Strom: So sieht die Ebene am Ende aus.</summary>
        public static ContentEdit NoTasks(string level)
        {
            return new ContentEdit("/" + level + ".json", "(?s)\"objectives\": \\[.*?\\n  \\]", "\"objectives\": []");
        }

        /// <summary>Kolonnen und Überfälle beginnen gleich statt nach Minuten.</summary>
        public static ContentEdit EarlyIncidents()
        {
            return new ContentEdit("tuning/economy.json", "\"(firstMinSeconds|firstMaxSeconds|calmSeconds)\": [0-9.]+", "\"$1\": 1");
        }
    }
}
