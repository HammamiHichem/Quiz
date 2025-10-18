using Game.Data;
using Game.Models;
using Microsoft.EntityFrameworkCore;

namespace Game.Data
{
    // Classe statique pour initialiser la base de données
    public static class DbInitializer
    {
        public static void Initialize(GameDbContext context)
        {
            // Assurez-vous que la base de données est créée et migrées
            // Ceci est généralement géré par les migrations, mais c'est une vérification de sécurité.
            context.Database.EnsureCreated();

            // Vérifie s'il y a déjà des questions dans la base de données.
            if (context.Questions.Any())
            {
                // La base de données contient déjà des données.
                return;
            }

            // --- JEU DE QUESTIONS PRÉDÉFINIES ---
            var questions = new Question[]
            {
                new Question
                {
                    Text = "Quelle est la capitale de la France ?",
                    CorrectAnswer = "Paris",
                    FakeAnswer1 = "Berlin",
                    FakeAnswer2 = "Rome"
                },
                new Question
                {
                    Text = "Quel est le plus grand mammifère terrestre ?",
                    CorrectAnswer = "L'éléphant d'Afrique",
                    FakeAnswer1 = "La baleine bleue",
                    FakeAnswer2 = "Le rhinocéros blanc" // La baleine bleue n'est pas terrestre.
                },
                new Question
                {
                    Text = "Combien de côtés a un heptagone ?",
                    CorrectAnswer = "Sept",
                    FakeAnswer1 = "Six",
                    FakeAnswer2 = "Huit"
                },
                new Question
                {
                    Text = "Qui a peint 'La Nuit étoilée' ?",
                    CorrectAnswer = "Vincent van Gogh",
                    FakeAnswer1 = "Claude Monet",
                    FakeAnswer2 = "Pablo Picasso"
                },
                new Question
                {
                    Text = "Quelle planète est connue comme la 'Planète Rouge' ?",
                    CorrectAnswer = "Mars",
                    FakeAnswer1 = "Jupiter",
                    FakeAnswer2 = "Vénus"
                }
            };

            // Ajout des questions à la base de données
            context.Questions.AddRange(questions);
            context.SaveChanges(); // Sauvegarde immédiate
        }
    }
}
