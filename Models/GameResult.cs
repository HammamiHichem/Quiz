// Ce fichier définit le modèle pour stocker les résultats du quiz dans la base de données.
using System;

namespace Game.Models
{
    public class GameResult
    {
        // Constructeur pour initialiser la date lors de la création d'un résultat
        public GameResult()
        {
            Date = DateTime.Now;
        }

        // Propriétés mappées à la base de données
        public int Id { get; set; } 
        public string Name { get; set; }
        public int Score { get; set; }
        public int TotalQuestions { get; set; }
        
        // PROPRIÉTÉ MANQUANTE AJOUTÉE POUR CORRIGER L'ERREUR CS1061
        public DateTime Date { get; set; }

        // Propriétés calculées pour l'affichage (non mappées à la DB, nécessaires pour la vue Index)

        // Pourcentage sous forme de fraction (double, entre 0.0 et 1.0)
        // Ceci est utilisé pour la logique de couleur dans la vue (@result.Percentage >= 0.75)
        public double Percentage => TotalQuestions > 0 ? (double)Score / TotalQuestions : 0.0;
        
        // Pourcentage formaté pour l'affichage (ex: "75%")
        public string PercentageDisplay => $"{Percentage:P0}";

        // Score au format X/Y (ex: "3/3 (100%)")
        public string ScoreDisplay => $"{Score}/{TotalQuestions} ({Percentage:P0})";
    }
}
