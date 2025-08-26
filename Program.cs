using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;

namespace GameLibraryApp
{
    public class Game
    {
        public int Id { get; set; }
        public string Title { get; set; }        
        public DateTime ReleaseDate { get; set; }
        public double Rating { get; set; }
        public decimal Price { get; set; }

        public List<Genre> Genres { get; set; } = new();

        public int PublisherId { get; set; }
        public Publisher Publisher { get; set; }
    }

    public class Genre
    {
        public int Id { get; set; }
        public string Name { get; set; }         
        public string Description { get; set; }
        public bool IsPopular { get; set; }
        public int AvgPlaytimeHours { get; set; }

        public List<Game> Games { get; set; } = new();
    }

    public class Publisher
    {
        public int Id { get; set; }
        public string Name { get; set; }         
        public string Country { get; set; }
        public int FoundedYear { get; set; }
        public string Website { get; set; }

        public List<Game> Games { get; set; } = new();
    }

    public class AppDbContext : DbContext
    {
        public DbSet<Game> Games { get; set; }
        public DbSet<Genre> Genres { get; set; }
        public DbSet<Publisher> Publishers { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.UseSqlServer("Server=HOME-PC\\MSSQLSERVER1;Database=GameLibraryDB;Trusted_Connection=True;TrustServerCertificate=True;");
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Game>()
                .HasMany(g => g.Genres)
                .WithMany(g => g.Games);

            modelBuilder.Entity<Game>()
                .HasOne(g => g.Publisher)
                .WithMany(p => p.Games)
                .HasForeignKey(g => g.PublisherId);
        }
    }

    public static class CrudService
    {
        public static List<T> GetAll<T>(AppDbContext db) where T : class => db.Set<T>().ToList();
        public static T GetById<T>(AppDbContext db, int id) where T : class => db.Set<T>().Find(id);

        public static void Add<T>(AppDbContext db, T entity) where T : class
        {
            db.Set<T>().Add(entity);
            db.SaveChanges();
        }

        public static void Update<T>(AppDbContext db, T entity) where T : class
        {
            db.Set<T>().Update(entity);
            db.SaveChanges();
        }

        public static void Delete<T>(AppDbContext db, int id) where T : class
        {
            var entity = db.Set<T>().Find(id);
            if (entity != null)
            {
                db.Set<T>().Remove(entity);
                db.SaveChanges();
            }
        }
    }

    public static class Queries
    {
        public static void PrintGamesByGenre(AppDbContext db, string genreName)
        {
            var genre = db.Genres
                .Include(g => g.Games) 
                .FirstOrDefault(g => g.Name == genreName);

            if (genre == null)
            {
                Console.WriteLine($"Жанр '{genreName}' не знайдено.");
                return;
            }

            Console.WriteLine($"\nІгри жанру {genreName}:");
            foreach (var game in genre.Games)
                Console.WriteLine($"- {game.Title}");
        }

        public static void PrintGenresByGame(AppDbContext db, string gameTitle)
        {
            var game = db.Games
                .Include(g => g.Genres) 
                .FirstOrDefault(g => g.Title == gameTitle);

            if (game == null)
            {
                Console.WriteLine($"Гра '{gameTitle}' не знайдена.");
                return;
            }

            Console.WriteLine($"\nЖанри гри {gameTitle}:");
            foreach (var genre in game.Genres)
                Console.WriteLine($"- {genre.Name}");
        }

        public static void PrintGamesByPublisher(AppDbContext db, string publisherName)
        {
            var publisher = db.Publishers.FirstOrDefault(p => p.Name == publisherName);

            if (publisher == null)
            {
                Console.WriteLine($"Видавця '{publisherName}' не знайдено.");
                return;
            }

            db.Entry(publisher).Collection(p => p.Games).Load(); 

            Console.WriteLine($"\nІгри видавця {publisherName}:");
            foreach (var game in publisher.Games)
                Console.WriteLine($"- {game.Title}");
        }
    }

    public static class Seeder
    {
        public static void Seed(AppDbContext db)
        {
            if (!db.Games.Any())
            {
                var publisher1 = new Publisher { Name = "CD Projekt", Country = "Poland", FoundedYear = 1994, Website = "cdprojekt.com" };
                var publisher2 = new Publisher { Name = "Mojang", Country = "Sweden", FoundedYear = 2009, Website = "minecraft.net" };

                var genre1 = new Genre { Name = "RPG", Description = "Role Playing Game", IsPopular = true, AvgPlaytimeHours = 100 };
                var genre2 = new Genre { Name = "Sandbox", Description = "Open-world creativity", IsPopular = true, AvgPlaytimeHours = 500 };
                var genre3 = new Genre { Name = "Shooter", Description = "Action shooting", IsPopular = true, AvgPlaytimeHours = 50 };

                var game1 = new Game { Title = "The Witcher 3", ReleaseDate = new DateTime(2015, 5, 19), Rating = 9.5, Price = 39.99M, Publisher = publisher1 };
                var game2 = new Game { Title = "Cyberpunk 2077", ReleaseDate = new DateTime(2020, 12, 10), Rating = 7.8, Price = 59.99M, Publisher = publisher1 };
                var game3 = new Game { Title = "Minecraft", ReleaseDate = new DateTime(2011, 11, 18), Rating = 9.0, Price = 29.99M, Publisher = publisher2 };

                game1.Genres.Add(genre1);
                game2.Genres.AddRange(new[] { genre1, genre3 });
                game3.Genres.Add(genre2);

                db.AddRange(publisher1, publisher2, genre1, genre2, genre3, game1, game2, game3);
                db.SaveChanges();
            }
        }
    }

    class Program
    {
        static void Main()
        {
            using var db = new AppDbContext();
            db.Database.EnsureCreated();
            Seeder.Seed(db);

            Console.WriteLine("Всі ігри:");
            foreach (var game in CrudService.GetAll<Game>(db))
                Console.WriteLine($"{game.Id}: {game.Title}");

            Queries.PrintGamesByGenre(db, "RPG");
            Queries.PrintGenresByGame(db, "Cyberpunk 2077");
            Queries.PrintGamesByPublisher(db, "CD Projekt");
        }
    }
}
