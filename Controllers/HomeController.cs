using Microsoft.AspNetCore.Mvc;
using Game.Models;
using System.Diagnostics;
using Game.Extensions;
using System.Text.Json;
using Game.Data; // Ajout du namespace pour GameDbContext
using Microsoft.EntityFrameworkCore; // Ajout pour ToListAsync, AnyAsync, etc.

namespace Game.Controllers
{
    public class HomeController : Controller
    {
        // Remplacement des listes statiques par le DbContext
        private readonly GameDbContext _context;

        // Clés de session
        private const string SessionNameKey = "UserName";
        private const string SessionQuizKey = "CurrentQuiz";
        private const string SessionScoreKey = "CurrentScore";

        // Injection du DbContext via le constructeur
        public HomeController(GameDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(string name = null)
        {
            // 1. Gérer la saisie du nom au chargement initial
            if (!string.IsNullOrWhiteSpace(name))
            {
                HttpContext.Session.SetString(SessionNameKey, name);
                return RedirectToAction("Index");
            }

            // Récupérer le nom de la session
            string userName = HttpContext.Session.GetString(SessionNameKey);
            
            // 2. Récupérer l'historique de la base de données
            
            // --- CORRECTION DE L'ERREUR LINQ ICI ---
            // EF Core ne peut pas trier par 'Percentage' (propriété non mappée/calculée).
            // Nous récupérons d'abord la liste complète (triée par score) dans l'application,
            // puis nous trions par Percentage en C#.
            var gameHistory = await _context.GameResults
                .OrderByDescending(g => g.Score) // Tri principal par Score (peut être effectué en SQL)
                .ToListAsync();
            
            // Tri secondaire par Percentage CÔTÉ CLIENT (en mémoire)
            gameHistory = gameHistory.OrderByDescending(g => g.Percentage).ToList();
            // ----------------------------------------

            if (string.IsNullOrEmpty(userName))
            {
                // Si l'utilisateur n'est pas logué, afficher le formulaire de login
                ViewData["ShowLogin"] = true;
                ViewData["History"] = gameHistory;
                return View();
            }

            // Si l'utilisateur est logué
            ViewData["ShowLogin"] = false;
            ViewData["UserName"] = userName;
            ViewData["History"] = gameHistory;
            
            // Afficher le score du dernier jeu si présent
            if (TempData["LastResult"] is string jsonResult)
            {
                // Désérialiser la chaîne JSON en objet GameResult
                var lastResult = JsonSerializer.Deserialize<GameResult>(jsonResult);
                
                if (lastResult != null)
                {
                    string message;
                    
                    // NOUVELLE LOGIQUE POUR LE FEEDBACK DU SCORE
                    switch (lastResult.Score)
                    {
                        case 0:
                        case 1:
                            message = $"Aïe ! Le score est seulement de {lastResult.ScoreDisplay}, {userName}. Réessayons pour améliorer cela ?";
                            break;
                        case 2:
                            message = $"Pas mal du tout, {userName} ! Votre score est de {lastResult.ScoreDisplay}. Encore un effort pour le sans-faute !";
                            break;
                        case 3:
                            message = $"Félicitations, {userName} ! C'est un parfait {lastResult.ScoreDisplay} ! C'est génial !";
                            break;
                        default:
                            message = $"Votre score est de {lastResult.ScoreDisplay}.";
                            break;
                    }
                    // FIN NOUVELLE LOGIQUE
                    
                    ViewData["Message"] = message;
                }
            }
            
            // Afficher les messages d'erreur ou de succès (ajoutés dans les autres actions)
            if (TempData["ErrorMessage"] != null)
            {
                ViewData["Message"] = TempData["ErrorMessage"];
            }
            if (TempData["SuccessMessage"] != null)
            {
                ViewData["Message"] = TempData["SuccessMessage"];
            }


            return View();
        }
        
        // Démarrer le Quiz
        public async Task<IActionResult> StartQuiz()
        {
            string userName = HttpContext.Session.GetString(SessionNameKey);
            if (string.IsNullOrEmpty(userName)) return RedirectToAction("Index");

            // Vérifier s'il y a des questions dans la DB
            if (!await _context.Questions.AnyAsync())
            {
                TempData["ErrorMessage"] = "No questions available in the database to start the quiz.";
                return RedirectToAction("Index");
            }

            // 1. Sélectionner 3 questions aléatoires depuis la DB
            // NOTE : Guid.NewGuid() dans un OrderBy peut être inefficace, mais nous le gardons ici
            // pour la simplicité.
            var randomQuestions = await _context.Questions.OrderBy(q => Guid.NewGuid()).Take(3).ToListAsync();

            // 2. Initialiser le quiz dans la session
            HttpContext.Session.SetObject(SessionQuizKey, randomQuestions);
            HttpContext.Session.SetInt32(SessionScoreKey, 0);

            // Rediriger vers la première question
            return RedirectToAction("TriviaTest", new { id = 0 }); 
        }

        // Afficher la question
        [HttpGet]
        public IActionResult TriviaTest(int id)
        {
            string userName = HttpContext.Session.GetString(SessionNameKey);
            List<Question> currentQuiz = HttpContext.Session.GetObject<List<Question>>(SessionQuizKey);
            
            if (string.IsNullOrEmpty(userName) || currentQuiz == null) return RedirectToAction("Index");

            if (id < 0 || id >= currentQuiz.Count)
            {
                // Fin du quiz
                return RedirectToAction("EndQuiz");
            }
            
            var question = currentQuiz[id];
            
            var model = new QuizViewModel
            {
                QuestionId = id,
                QuestionText = question.Text,
                Answers = question.GetShuffledAnswers() // Réponses mélangées
            };

            ViewData["UserName"] = userName;
            ViewData["TotalQuestions"] = currentQuiz.Count;
            ViewData["CurrentQuestionNumber"] = id + 1;

            return View(model);
        }

        // Soumettre la réponse et passer à la suivante
        [HttpPost]
        public IActionResult TriviaTest(QuizViewModel model)
        {
            List<Question> currentQuiz = HttpContext.Session.GetObject<List<Question>>(SessionQuizKey);
            
            if (currentQuiz == null || model.QuestionId < 0 || model.QuestionId >= currentQuiz.Count)
            {
                return RedirectToAction("Index"); // Erreur ou quiz non démarré
            }
            
            // 1. Valider que l'utilisateur a sélectionné une réponse
            if (string.IsNullOrEmpty(model.SelectedAnswer))
            {
                ModelState.AddModelError("", "All questions should be answered before users can submit.");
                // Recharge la vue avec les données nécessaires
                var question = currentQuiz[model.QuestionId];
                model.QuestionText = question.Text;
                model.Answers = question.GetShuffledAnswers();
                ViewData["UserName"] = HttpContext.Session.GetString(SessionNameKey);
                ViewData["TotalQuestions"] = currentQuiz.Count;
                ViewData["CurrentQuestionNumber"] = model.QuestionId + 1;
                return View(model);
            }

            // 2. Vérifier la réponse et mettre à jour le score
            var currentQuestion = currentQuiz[model.QuestionId];
            int currentScore = HttpContext.Session.GetInt32(SessionScoreKey) ?? 0;

            if (model.SelectedAnswer == currentQuestion.CorrectAnswer)
            {
                currentScore++;
            }
            
            HttpContext.Session.SetInt32(SessionScoreKey, currentScore);

            // 3. Passer à la question suivante
            return RedirectToAction("TriviaTest", new { id = model.QuestionId + 1 });
        }

        // Fin du quiz
        public async Task<IActionResult> EndQuiz()
        {
            string userName = HttpContext.Session.GetString(SessionNameKey);
            List<Question> currentQuiz = HttpContext.Session.GetObject<List<Question>>(SessionQuizKey);
            int finalScore = HttpContext.Session.GetInt32(SessionScoreKey) ?? 0;

            if (string.IsNullOrEmpty(userName) || currentQuiz == null) return RedirectToAction("Index");

            // 1. Enregistrer le résultat dans la base de données
            var result = new GameResult
            {
                Name = userName,
                Score = finalScore,
                TotalQuestions = currentQuiz.Count
                // L'ID sera généré automatiquement par la base de données
            };

            await _context.GameResults.AddAsync(result);
            await _context.SaveChangesAsync();
            
            // 2. Supprimer les données du quiz de la session
            HttpContext.Session.Remove(SessionQuizKey);
            HttpContext.Session.Remove(SessionScoreKey);
            
            // 3. Stocker le résultat dans TempData en le SÉRIALISANT en JSON
            TempData["LastResult"] = JsonSerializer.Serialize(result); 
            
            // 4. Rediriger vers l'accueil pour afficher le résultat et le tableau de bord mis à jour
            return RedirectToAction("Index");
        }

        // Afficher le formulaire d'ajout de question
        [HttpGet]
        public IActionResult AddQuestion()
        {
             // Logique d'authentification simple (facultative)
            string userName = HttpContext.Session.GetString(SessionNameKey);
            if (string.IsNullOrEmpty(userName)) return RedirectToAction("Index");
            
            return View(new Question());
        }

        // Soumettre le formulaire d'ajout de question
        [HttpPost]
        public async Task<IActionResult> AddQuestion(Question newQuestion)
        {
            // 1. Validation de base
            if (string.IsNullOrWhiteSpace(newQuestion.Text) || newQuestion.Text.Length < 15)
            {
                ModelState.AddModelError(nameof(newQuestion.Text), "Question should be at least 15 characters.");
            }
            if (string.IsNullOrWhiteSpace(newQuestion.CorrectAnswer) || string.IsNullOrWhiteSpace(newQuestion.FakeAnswer1) || string.IsNullOrWhiteSpace(newQuestion.FakeAnswer2))
            {
                ModelState.AddModelError("", "Correct Answer and Fake Answers must be filled.");
            }

            if (ModelState.IsValid)
            {
                // 2. Sauvegarde dans la base de données
                await _context.Questions.AddAsync(newQuestion);
                await _context.SaveChangesAsync();
                
                // 3. Redirection avec un message de succès
                TempData["SuccessMessage"] = "Question was added successfully!";
                return RedirectToAction("Index");
            }
            
            // S'il y a des erreurs, revenir à la vue
            return View(newQuestion);
        }

        public IActionResult Logout()
        {
            HttpContext.Session.Clear(); // Effacer toutes les données de session
            return RedirectToAction("Index");
        }
    }
}
