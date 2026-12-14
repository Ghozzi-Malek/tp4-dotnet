using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace MovieRental.Models;

public class ApplicationUser : IdentityUser
{
    [StringLength(100)]
    public string City { get; set; } = "";

    // Référence logique vers Customer, qui est dans la base de location : aucune clé étrangère possible
    // entre deux bases. Reste null tant que le client n'a pas pu être créé (voir UserService).
    public int? CustomerId { get; set; }
}
