
// TODO : Evolution
    /*
    Prévoir l'injection d'une culture/langue dans le constructeur pour la localisation des textes par défaut.
 
     Continuer lang et message

    support link, markdown, ...
    Ajouter possibilité d'ajouter un textbox ou un contentcontrol
    style pour le message et les couleurs
    possibilité de fenêtre redimensionnable
    voir pour support de fenetre non modal et récupération retour
    Bouton par défaut

    définir icone pour la fenêtre : public void SetWindowIcon(DialogIcon iconType)
{
    string iconPath = iconType switch
    {
        DialogIcon.Error => "resm:WebMarks.Assets.error.ico",
        DialogIcon.Warning => "resm:WebMarks.Assets.warning.ico",
        _ => "resm:WebMarks.Assets.app_main_icon.ico" // Fallback sur le logo de l'app
    };
    
    this.Icon = new WindowIcon(AssetLoader.Open(new Uri(iconPath)));
}

*/
