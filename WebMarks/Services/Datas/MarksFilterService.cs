using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using WebMarks.Core;
using WebMarks.Models;



namespace WebMarks.Services.Datas;


/// <summary>
/// Service de filtrage pour les entités <see cref="Mark"/>.
/// </summary>
public class MarksFilterService : IFilterService<Mark>
{
	private readonly Dictionary<string, Func<Mark, bool>> _staticPatterns;

	public List<string> PatternKeys => _staticPatterns.Keys.ToList();

	public MarksFilterService()
	{
		_staticPatterns = new(StringComparer.OrdinalIgnoreCase)
		{
			{ "NONE", _ => true },
			{ "IMAGES", x => Config.ImagesExtension.Any(ext => x.Url.EndsWith($".{ext}", StringComparison.OrdinalIgnoreCase)) },
			{ "*.JPG", x => x.Url.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) },
			{ "*.PNG", x => x.Url.EndsWith(".png", StringComparison.OrdinalIgnoreCase) },
			{ "*.TIFF", x => x.Url.EndsWith(".tiff", StringComparison.OrdinalIgnoreCase) },
			{ "*.PDF", x => x.Url.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase) },
			{ "*.ZIP", x => x.Url.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) },
			{ "*.RAR", x => x.Url.EndsWith(".rar", StringComparison.OrdinalIgnoreCase) },
			{ "*.CBZ", x => x.Url.EndsWith(".cbz", StringComparison.OrdinalIgnoreCase) },
			{ "*.CBR", x => x.Url.EndsWith(".cbr", StringComparison.OrdinalIgnoreCase) },
			{ "*.EXE", x => x.Url.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) },
			{ "CHECKED", x => x.Check?.IsChecked ?? false },
			{ "UNCHECKED", x => !(x.Check?.IsChecked ?? false) }
		};
	}

	public Func<Mark, bool> GetPredicate(string? pattern)
	{
		if (string.IsNullOrWhiteSpace(pattern))
			return _staticPatterns["NONE"];

		// 1. Patterns Statiques (Dictionnaire)
		if (_staticPatterns.TryGetValue(pattern, out var staticFunc))
			return staticFunc;

		// 2. Patterns Dynamiques Spéciaux (ex: reg:)
		if (pattern.StartsWith("reg:", StringComparison.OrdinalIgnoreCase))
		{
			var regex = new Regex(pattern[4..]);
			return x => regex.IsMatch(x.Url);
		}

		// 3. Recherche textuelle par défaut (URL ou Titre)
		return x => x.Url.Contains(pattern, StringComparison.OrdinalIgnoreCase)
				 || (x.Title?.Contains(pattern, StringComparison.OrdinalIgnoreCase) ?? false);
	}

	/// <summary>
	/// Pour les filtres complexes type "Doublons" (GroupBy), on surcharge Execute 
	/// car le Predicate seul ne suffit pas.
	/// </summary>
	public IEnumerable<Mark> Execute(IEnumerable<Mark> lst, string pattern)
	{
		if (string.IsNullOrWhiteSpace(pattern)) return lst;

		return pattern.ToUpper() switch
		{
			"TITLE" => lst.GroupBy(x => x.Title)
						  .Where(g => g.Count() > 1 && !string.IsNullOrEmpty(g.Key))
						  .SelectMany(g => g),

			"NOANCRE" => lst.GroupBy(x => x.Url.Split('#')[0])
							.Where(g => g.Count() > 1)
							.SelectMany(g => g),

			"ID" => lst.GroupBy(x => Regex.Match(x.Url, "(/[0-9]*/)")?.Value)
					   .Where(g => !string.IsNullOrEmpty(g.Key) && g.Count() > 1)
					   .SelectMany(g => g),

			_ => lst.Where(GetPredicate(pattern))
		};
	}
}


public class MarksFilterService_OLD
{
	private readonly Dictionary<string, Func<List<Mark>, string, IEnumerable<Mark>>> _definedPattern = new()
		{
			//RESET
			{ "NONE", (lst, pattern) => lst  },
			// FILES
			//{ "FILES", (lst, pattern) => lst.Where(x => x.Meta.IsFile) },
			//{ "NOFILES", (lst,  pattern) => lst.Where(x => !x.IsFile).ToList() },
			//IMAGES
			{"IMAGES", (lst, pattern) => lst.Where(x => Config.ImagesExtension.Contains(x.Url.Split('.').Last(), StringComparer.OrdinalIgnoreCase)) },
			{ "*.JPG", (lst, pattern) => lst.Where(x => x.Url.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase)) },
			{ "*.PNG", (lst, pattern) => lst.Where(x => x.Url.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) },
			{ "*.TIFF", (lst, pattern) => lst.Where(x => x.Url.EndsWith(".tiff", StringComparison.OrdinalIgnoreCase)) },
			//OTHER FILES		
			{ "*.PDF", (List<Mark> lst, string pattern) => lst.Where(x => x.Url.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)) },
			{ "*.ZIP", (List<Mark> lst, string pattern) => lst.Where(x => x.Url.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) },
			{ "*.RAR", (List<Mark> lst, string pattern) => lst.Where(x => x.Url.EndsWith(".rar", StringComparison.OrdinalIgnoreCase)) },
			{ "*.CBZ", (List<Mark> lst, string pattern) => lst.Where(x => x.Url.EndsWith(".cbz", StringComparison.OrdinalIgnoreCase)) },
			{ "*.CBR", (List<Mark> lst, string pattern) => lst.Where(x => x.Url.EndsWith(".cbr", StringComparison.OrdinalIgnoreCase)) },
			{ "*.EXE", (List<Mark> lst, string pattern) => lst.Where(x => x.Url.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) },
			//CHECK
			{ "CHECKED", (List<Mark> lst, string pattern) => lst.Where(x => x.Check?.IsChecked ?? false) },
			{ "UNCHECKED", (List<Mark> lst, string pattern) => lst.Where(x => !x.Check?.IsChecked ?? true) },
			//TODO : CHECK RESULT
			//ERROR
			//{ "ERROR", (List<Mark> lst, string pattern) => lst.Where(x => x.Check.ReturnCode < 0 ) },
			//-1 -2 -3 , ...
			//{ "404", (List<Mark> lst, string pattern) => lst.Where(x => x.Chk.StatusCode == "404") },
			//{ "-1", (List<Mark> lst, string pattern) => lst.Where(x => x.Chk.StatusCode == "-1") },
			//404 - 200 - -3 -...
			//{ "DOUBLE", (List<Mark> lst, string pattern) => lst.GroupBy(x => x.UlrWithoutScheme).Where(g => g.Count() > 1).SelectMany(grp => grp.ToList()) },
			//{ "SAMELINK", (List<Mark> lst, string pattern) => lst.GroupBy(x => x.UrlCleanedString).Where(g => g.Count() > 1).SelectMany(grp => grp.ToList()) },
			{ "TITLE", (List<Mark> lst, string pattern) => lst.GroupBy(x => x.Title).Where(g => g.Count() > 1).SelectMany(grp => grp)},
			{ "ID", (List<Mark> lst, string pattern) => lst.GroupBy(x => Regex.Match(x.Url, "(/[0-9]*/)")).Where(g => g.Count() > 1).SelectMany(grp => grp)},
			//{ "DOMAINE", (List<Mark> lst, string pattern) => lst.Where(x => x.UrlIsDomain())},
			//{ "SIMILARTITLTE", (List<Mark> lst, string pattern) => lst.Where(x => x.UrlIsDomain()) },
			//{ "ID", (List<Mark> lst, string pattern) => lst.Where(x => x.UrlIsDomain())} //TODO
			
			{ "TESTTEMP", (List<Mark> lst, string pattern) => lst.GroupBy(x => x.Url.Split('?')[0]).Where(g => g.Count() > 1).SelectMany(grp => grp)},
			{ "NOANCRE", (List<Mark> lst, string pattern) => lst.GroupBy(x => x.Url.Split('#')[0]).Where(g => g.Count() > 1).SelectMany(grp => grp)},
		};



	public List<string> PatternKeys => [.. _definedPattern.Keys];



	/*

		public List<Mark> Execute(List<Mark> lst, string patterns, Domain[] domains) //FIXME : EXECUTE 2 times because unselect from listbox
		{
			if (lst.Count == 0)
				return lst;

			if (patterns.StartsWith("reg:"))
				return Test(lst, patterns, domains);


			DelFilterPattern<Mark> temp = GetPatternFilter(patterns);
			lst = temp(lst, patterns);



			if (domains.Length > 0)
			{
				DelMarkFilterDomains filterDomains = GetFilterDomains();
				lst = filterDomains(lst, domains);
			}

			return lst;
		}


		public List<Mark> Test(List<Mark> lst, string patterns, Domain[] domains)
		{
			patterns = patterns.Replace("reg:", "");

			System.Text.RegularExpressions.Regex regex = new System.Text.RegularExpressions.Regex(patterns);//@"videos/([0-9]*)/");

			List<Mark> temp = lst.GroupBy(x => regex.Match(x.Url).Value).Where(g => g.Count() > 1).SelectMany(grp => grp.ToList()).ToList();

			return temp;
		}







		public DelFilterPattern<Mark> GetPatternFilter(string patternSearch)
		{
			//TODO :
			//pattern avec + - ET OU ... pour multiple filtre... =>add array to return for multiple delegate

			if (string.IsNullOrEmpty(patternSearch))
				return _definedPattern["NONE"];

			if (_definedPattern.Keys.Contains(patternSearch))
				return _definedPattern[patternSearch];

			return (List<Mark> lst, string pattern)
					=> lst.Where(
						x => x.Url.Contains(pattern, StringComparison.OrdinalIgnoreCase)
						|| x.Title.Contains(pattern, StringComparison.CurrentCultureIgnoreCase)
						).ToList();
		}

		public DelMarkFilterDomains GetFilterDomains()
		{
			return (List<Mark> lst, Domain[] domains) =>
			{
				string[] hostname = domains.Select(x => x.HostName).ToArray();
				return lst.Where(x => hostname.Contains(x.HostName)).ToList();
			};
		}
	*/





}


/*Voici la conversion de ton
MarksFilterService pour qu'il soit compatible avec ton interface IFilterService<Mark> et optimisé pour DynamicData.
Le défi ici est que certaines de tes règles (comme TITLE ou ID) utilisent des GroupBy. En mode "Prédicat" (élément par élément), on ne peut pas savoir si un élément est un doublon sans regarder la liste complète. Pour régler cela, on injecte la source dans le prédicat ou on utilise une approche hybride.
csharp
*/



/*

Utilisez le code avec précaution.
Points clés de la conversion :

    Simplification des extensions : Au lieu de Split('.').Last(), on utilise EndsWith qui est plus robuste contre les URLs complexes.
    Gestion des GroupBy : Les filtres comme TITLE ou ID ne peuvent pas fonctionner via GetPredicate dans DynamicData sans une logique de "Source" externe. Dans ton ViewModel, si l'utilisateur saisit "TITLE", il est préférable d'utiliser la méthode Execute complète.
    Regex : J'ai ajouté le support du préfixe reg: que tu avais dans ton ancien code.
    Null-Safety : Ajout de vérifications sur x.Title et x.Check pour éviter les NullReferenceException.

Attention : Pour les filtres de type "Doublons" (TITLE, ID, etc.), DynamicData a besoin de recalculer par rapport à la collection entière. Si tu veux les utiliser dans ton pipeline ToObservableChangeSet(), il faudra utiliser l'opérateur .Transform() ou rafraîchir manuellement la source.
Souhaites-tu que je te montre comment intégrer ces filtres de doublons spécifiquement dans ton pipeline réactif ?*/