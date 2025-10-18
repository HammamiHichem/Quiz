namespace Game.Models
{
    public class Question
    {
        public int Id { get; set; }
        public string Text { get; set; }
        public string CorrectAnswer { get; set; }
        public string FakeAnswer1 { get; set; }
        public string FakeAnswer2 { get; set; }

        public List<string> GetShuffledAnswers()
        {
            var answers = new List<string> { CorrectAnswer, FakeAnswer1, FakeAnswer2 };
            // Simple shuffle (Fisher-Yates)
            var rng = new Random();
            int n = answers.Count;
            while (n > 1)
            {
                n--;
                int k = rng.Next(n + 1);
                string value = answers[k];
                answers[k] = answers[n];
                answers[n] = value;
            }
            return answers;
        }
    }
}