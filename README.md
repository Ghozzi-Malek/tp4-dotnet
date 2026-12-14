# MovieRental – TP4

Application ASP.NET Core MVC (.NET 10) de location de films : architecture en couches, requêtes LINQ et ASP.NET Core Identity.
Compte rendu (réponses Q1 à Q11, SQL, captures) : [docs/compte-rendu.pdf](docs/compte-rendu.pdf).

## Lancer l'application

Prérequis : SDK .NET 10, outil `dotnet-ef`, MongoDB sur `localhost:27017` (sans lui, seuls les avis sont indisponibles).

```bash
cd MovieRental
dotnet ef database update --context CatalogDbContext
dotnet ef database update --context RentalDbContext
dotnet ef database update --context AppIdentityDbContext

# Mot de passe du compte administrateur : 8 caractères, une majuscule, une minuscule et un chiffre
dotnet user-secrets set "AdminUser:Password" "<mot de passe>"

dotnet run
```

L'application est disponible sur http://localhost:5087. Le compte administrateur (`admin@movierental.example`)
est créé au premier démarrage. Les User Secrets ne sont lus qu'en développement ; ailleurs, utiliser la variable
d'environnement `AdminUser__Password`.

## Organisation

Controller → Service → Repository → DbContext

| Contexte | Base SQLite | Contenu |
|---|---|---|
| `CatalogDbContext` | `Cinema.db` | Films, genres |
| `RentalDbContext` | `Rental.db` | Clients, abonnements, locations |
| `AppIdentityDbContext` | `Identity.db` | Utilisateurs, rôles |

Les avis sont dans MongoDB (`ReviewRepository`).
