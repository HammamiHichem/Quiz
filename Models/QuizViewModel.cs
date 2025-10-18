namespace Game.Models
{
    public class QuizViewModel
    {
        public int QuestionId { get; set; }
        public string QuestionText { get; set; }
        public List<string> Answers { get; set; } = new List<string>();
        public string SelectedAnswer { get; set; } // Pour le Post
    }
}