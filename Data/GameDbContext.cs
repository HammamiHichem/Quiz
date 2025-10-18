using Microsoft.EntityFrameworkCore;
using Game.Models;

namespace Game.Data
{
    public class GameDbContext : DbContext
    {
        public GameDbContext(DbContextOptions<GameDbContext> options)
            : base(options)
        {
        }

        // Représente la table 'Questions' dans la base de données
        public DbSet<Question> Questions { get; set; }
        
        // Représente la table 'GameResults' dans la base de données
        public DbSet<GameResult> GameResults { get; set; }

        // Vous pouvez ajouter une configuration pour les tables si nécessaire
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            
            // Exemple : Définir la propriété 'Name' dans GameResult comme requise
            modelBuilder.Entity<GameResult>()
                .Property(g => g.Name)
                .IsRequired();
        }
    }
}