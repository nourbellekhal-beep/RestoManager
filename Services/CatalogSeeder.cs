using Microsoft.EntityFrameworkCore;
using RestoManager.Data;
using RestoManager.Models;

namespace RestoManager.Services;

public static class CatalogSeeder
{
    public static async Task SeedAsync(ApplicationDbContext db)
    {

        if (!await db.RestaurantTables.AnyAsync())
        {
            for (var number = 1; number <= 12; number++)
            {
                var capacity = number <= 4 ? 2 : number <= 8 ? 4 : 6;
                db.RestaurantTables.Add(new RestaurantTable
                {
                    TableNumber = number,
                    Capacity = capacity
                });
            }

            await db.SaveChangesAsync();
        }

        if (!await db.Categories.AnyAsync() && !await db.Dishes.AnyAsync())
        {
            var categories = new[]
            {
                "Petit-déjeuner / Entrées",
                "Déjeuner / Plats",
                "Dîner / Tajines",
                "Soupes",
                "Desserts",
                "Accompagnements",
                "Boissons"
            };

            var categoryIds = new Dictionary<string, int>();
            foreach (var name in categories)
            {
                var category = new Category { Name = name };
                db.Categories.Add(category);
                await db.SaveChangesAsync();
                categoryIds[name] = category.Id;
            }

            foreach (var dish in Menu())
            {
                db.Dishes.Add(new Dish
                {
                    Name = dish.Name,
                    Description = dish.Description,
                    Price = dish.Price,
                    StockQuantity = dish.Stock,
                    IsAvailable = dish.Stock > 0,
                    ImageUrl = dish.Image,
                    CategoryId = categoryIds[dish.Category]
                });
            }

            await db.SaveChangesAsync();
        }

        await SeedFeaturedDishesAsync(db);

        var localMenuImages = Menu()
            .Select(dish => dish.Image)
            .Where(image => image.StartsWith("/images/dishes/photo-", StringComparison.OrdinalIgnoreCase))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var dishesWithExternalMenuImages = await db.Dishes
            .Where(dish => dish.ImageUrl != null && dish.ImageUrl.StartsWith("https://images.unsplash.com/"))
            .ToListAsync();
        var imagesUpdated = false;
        foreach (var dish in dishesWithExternalMenuImages)
        {
            if (!Uri.TryCreate(dish.ImageUrl, UriKind.Absolute, out var imageUri))
            {
                continue;
            }

            var localImage = $"/images/dishes/{Path.GetFileName(imageUri.AbsolutePath)}.jpg";
            if (!localMenuImages.Contains(localImage))
            {
                continue;
            }

            dish.ImageUrl = localImage;
            imagesUpdated = true;
        }

        if (imagesUpdated)
        {
            await db.SaveChangesAsync();
        }

        if (!await db.PromoCodes.AnyAsync())
        {
            db.PromoCodes.AddRange(
                new PromoCode { Code = "BIENVENUE", Percent = 10m, IsActive = true },
                new PromoCode { Code = "ETUDIANT", Percent = 5m, IsActive = true },
                new PromoCode { Code = "MIDI", Percent = 15m, IsActive = true });
            await db.SaveChangesAsync();
        }
    }

    private static async Task SeedFeaturedDishesAsync(ApplicationDbContext db)
    {
        var featuredDishes = FeaturedDishes().ToList();
        var featuredNames = featuredDishes.Select(dish => dish.Name).ToArray();
        var existingNames = await db.Dishes
            .AsNoTracking()
            .Where(dish => featuredNames.Contains(dish.Name))
            .Select(dish => dish.Name)
            .ToListAsync();
        var missingDishes = featuredDishes
            .Where(dish => !existingNames.Contains(dish.Name, StringComparer.OrdinalIgnoreCase))
            .ToList();

        if (missingDishes.Count == 0)
        {
            return;
        }

        var categories = await db.Categories.ToListAsync();
        var categoriesByName = new Dictionary<string, Category>(StringComparer.OrdinalIgnoreCase);
        foreach (var categoryName in missingDishes.Select(dish => dish.Category).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var category = categories.FirstOrDefault(existing =>
                string.Equals(existing.Name, categoryName, StringComparison.OrdinalIgnoreCase));
            if (category is null)
            {
                category = new Category { Name = categoryName };
                db.Categories.Add(category);
                categories.Add(category);
            }

            categoriesByName[categoryName] = category;
        }

        await db.SaveChangesAsync();

        foreach (var dish in missingDishes)
        {
            db.Dishes.Add(new Dish
            {
                Name = dish.Name,
                Description = dish.Description,
                Price = dish.Price,
                StockQuantity = 12,
                IsAvailable = true,
                ImageUrl = dish.Image,
                CategoryId = categoriesByName[dish.Category].Id
            });
        }

        await db.SaveChangesAsync();
    }

    private static IEnumerable<(string Category, string Name, string Description, decimal Price, string Image)> FeaturedDishes()
    {
        yield return ("plats marocaines", "Couscous royal au poulet et aux pruneaux", "Savourez un couscous royal riche en saveurs avec du poulet et des pruneaux.", 80m, "/images/dishes/9503f4a8dbdd49d5982eb0d9f39c8534.jpeg");
        yield return ("Petit-déjeuner", "pancakes", "Petite crêpe épaisse et moelleuse, cuite à la poêle.", 30m, "/images/dishes/ab41dd336ab84e3983dab9a5d6c7cb2f.jpg");
        yield return ("Petit-déjeuner", "Petit Déjeuner Continental", "Avec boisson chaude, viennoiserie, pain complet et jus.", 53m, "/images/dishes/8244b8c7a57b44fd92738eb6800c6edd.jpg");
        yield return ("Petit-déjeuner", "petit-déjeuner marocain Crêpes et pains", "Msemen, baghrir et pains marocains servis avec du miel.", 61m, "/images/dishes/e5792c05c3a64c3e8f5c0436df1ffa97.jpg");
        yield return ("Pizzas", "Pizza Margherita", "Pâte à pizza, sauce tomate et mozzarella.", 72m, "/images/dishes/5e1d81091fe441c8a41db8b8de9edeab.jpg");
    }

    private static IEnumerable<(string Category, string Name, string Description, decimal Price, int Stock, string Image)> Menu()
    {
        yield return ("Petit-déjeuner / Entrées", "Msemen", "Feuilleté marocain, servi chaud.", 18m, 24, "/images/dishes/photo-1509440159596-0249088772ff.jpg");
        yield return ("Petit-déjeuner / Entrées", "Baghrir", "Crêpes mille trous au miel.", 22m, 18, "/images/dishes/photo-1567620905732-2d1ec7ab7445.jpg");
        yield return ("Petit-déjeuner / Entrées", "Salade marocaine", "Tomates, concombre, oignon et olives.", 35m, 16, "/images/dishes/photo-1512621776951-a57141f2eefd.jpg");

        yield return ("Déjeuner / Plats", "Couscous royal", "Semoule, légumes et viandes.", 95m, 12, "/images/dishes/photo-1541518763669-27fef04b14ea.jpg");
        yield return ("Déjeuner / Plats", "Pastilla au poulet", "Feuilleté sucré-salé aux amandes.", 78m, 10, "/images/dishes/photo-1604908176997-125f25cc6f3d.jpg");
        yield return ("Déjeuner / Plats", "Brochettes mixtes", "Bœuf et poulet grillés.", 88m, 14, "/images/dishes/photo-1555939594-58d7cb561ad1.jpg");

        yield return ("Dîner / Tajines", "Tajine poulet citron", "Poulet, citron confit et olives.", 92m, 11, "/images/dishes/photo-1547592166-23ac45744acd.jpg");
        yield return ("Dîner / Tajines", "Tajine kefta", "Boulettes, œuf et sauce tomate.", 85m, 13, "/images/dishes/photo-1476224203421-9ac39bcb3327.jpg");
        yield return ("Dîner / Tajines", "Tajine agneau pruneaux", "Agneau mijoté, pruneaux et amandes.", 120m, 8, "/images/dishes/photo-1512058564366-18510be2db19.jpg");

        yield return ("Soupes", "Harira", "Soupe de lentilles, pois chiches et coriandre.", 28m, 20, "/images/dishes/photo-1547592166-23ac45744acd.jpg");
        yield return ("Soupes", "Bissara", "Velouté de fèves à l'huile d'olive.", 26m, 15, "/images/dishes/photo-1476718406336-bb5a9690ee2a.jpg");
        yield return ("Soupes", "Soupe de légumes", "Légumes de saison mijotés.", 24m, 18, "/images/dishes/photo-1547592166-23ac45744acd.jpg");

        yield return ("Desserts", "Cornes de gazelle", "Pâtisserie aux amandes.", 30m, 22, "/images/dishes/photo-1551024601-bec78aea704b.jpg");
        yield return ("Desserts", "Orange à la cannelle", "Oranges, fleur d'oranger et cannelle.", 25m, 16, "/images/dishes/photo-1547514701-42782101795e.jpg");
        yield return ("Desserts", "Cheesecake", "En rupture jusqu'au prochain service.", 42m, 0, "/images/dishes/photo-1533134242443-d4fd215305ad.jpg");

        yield return ("Accompagnements", "Pain maison", "Pain rond du jour.", 8m, 40, "/images/dishes/photo-1509440159596-0249088772ff.jpg");
        yield return ("Accompagnements", "Frites", "Pommes de terre frites.", 18m, 25, "/images/dishes/photo-1573080496219-bb080dd4f877.jpg");
        yield return ("Accompagnements", "Riz safrané", "Riz parfumé au safran.", 16m, 20, "/images/plats/riz-safrane.jpg");

        yield return ("Boissons", "Thé à la menthe", "Thé vert, menthe fraîche.", 15m, 30, "/images/dishes/photo-1556679343-c7306c1976bc.jpg");
        yield return ("Boissons", "Jus d'orange", "Pressé à la commande.", 20m, 18, "/images/dishes/photo-1600271886742-f049cd451bba.jpg");
        yield return ("Boissons", "Eau minérale", "Bouteille 50 cl.", 10m, 36, "/images/dishes/photo-1560023907-5f339617ea30.jpg");
    }
}
