
namespace WebMarks.Models;

/// <summary>
/// Représente l'état de validité d'un hôte (nom de domaine) lors de la vérification.
/// </summary>
public enum HostExist
{
    Unknown,    // État initial, non vérifié
    Valid,      // L'hôte est résolu et accessible
    NotFound,
    ConnectionRefused,
    Invalid,    // L'hôte existe mais n'est pas accessible
    Timeout,    // Timeout lors de la vérification
    Error       // Erreur générale de résolution ou SSL
}