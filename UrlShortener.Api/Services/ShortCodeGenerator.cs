namespace UrlShortener.Api.Services
{
    public class ShortCodeGenerator
    {
        private const string Characters =
        "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";

        private const int CodeLength = 6;

        public string Generate()
        {
            var random = Random.Shared;
            var chars = new char[CodeLength];

            for (int i = 0; i < CodeLength; i++)
            {
                chars[i] = Characters[random.Next(Characters.Length)];
            }

            return new string(chars);
        }
    }
}
