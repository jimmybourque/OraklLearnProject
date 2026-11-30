# 06 — Recherche enrichie, filtres et recommandations du catalogue

## Proposition

Faire évoluer le catalogue vers une recherche paginée et filtrable, puis ajouter un classement hybride lexical et sémantique ainsi que des recommandations explicables.

## Constat dans l’existant

[BookCacheProcessor.cs](../../JbtiEvolution.OraklLearn.Catalog/Processors/BookCacheProcessor.cs) construit un index en mémoire sur les étiquettes, le titre, le résumé et les chapitres. Il applique un score pondéré, utilise Soundex et retourne les dix meilleurs livres. La recherche des examens est plus limitée et repose surtout sur le titre. Le contrat [Catalog.Dto](../../JbtiEvolution.OraklLearn.Catalog.Dto) n’expose ni pagination, ni facettes, ni tri.

Cette base lexicale est utile et doit être conservée comme mode rapide et solution de repli.

## Valeur d’affaires

- Faciliter la découverte lorsque le catalogue dépasse quelques dizaines de contenus.
- Permettre des recherches par langue, format, durée, type et date.
- Augmenter la réutilisation des livres et examens déjà produits.
- Réduire les générations redondantes et leur coût.

## Produit minimal viable

1. Ajouter pagination par curseur, nombre total approximatif et tri.
2. Ajouter des filtres : type, langue, auteur, date de publication, présence audio, durée de lecture et étiquettes.
3. Enrichir l’index des examens avec description, langue, livre lié, types et nombre de questions.
4. Retourner les facettes disponibles et les raisons principales du classement.
5. Conserver la recherche actuelle lorsqu’aucun nouveau filtre n’est demandé.
6. Ajouter des suggestions de requête et contenus apparentés fondées sur les métadonnées.

## Évolution des contrats

CatalogSearchRequest devrait porter :

- Query.
- Kinds.
- Languages.
- Tags.
- HasAudio.
- PublishedFrom et PublishedTo.
- MinReadingMinutes et MaxReadingMinutes.
- Sort : relevance, newest, title ou popularity.
- Cursor et PageSize borné.

CatalogSearchResponse devrait porter Items, NextCursor, Facets et AppliedQuery. Chaque item peut inclure MatchReasons, par exemple étiquette exacte, titre proche ou chapitre pertinent.

## Intégration proposée

| Couche | Modification |
|---|---|
| Types et Catalog.Dto | Étendre les entrées d’index et les contrats de recherche |
| Indexer | Calculer les nouveaux champs lors de publication et réparer les entrées anciennes |
| Catalog | Introduire une version 2 de l’index et un pipeline de filtres avant classement |
| API | Étendre le proxy CatalogController sans exposer l’adresse interne du catalogue |
| Portail et Admin | Ajouter filtres, pagination et explication compacte des correspondances |

Les anciennes entrées doivent être migrées par reconstruction complète de l’index. Un champ IndexSchemaVersion permet au Catalog de refuser un mélange incohérent.

## Recherche sémantique

En phase 2, un vecteur peut être calculé sur le titre, le résumé, les étiquettes et les titres de chapitres. Le score final combine :

- score lexical actuel.
- proximité sémantique.
- fraîcheur avec poids limité.
- popularité issue du nombre de liens de profils, sans exposer les identités.

La recherche vectorielle peut réutiliser le connecteur de la suggestion 05. Elle ne doit pas être un prérequis au premier incrément.

## Recommandations

Commencer par des recommandations explicables :

- contenus partageant des étiquettes.
- examens reliés au même livre.
- livres proches d’un contenu de la collection.
- contenus populaires dans la même langue.

Une recommandation personnalisée ne doit pas utiliser les réponses détaillées de révision sans consentement et politique explicites.

## Critères d’acceptation

- La pagination ne retourne pas deux fois le même contenu.
- Les filtres sont appliqués avant la limite du nombre de résultats.
- Une ancienne requête par mots-clés continue de fonctionner.
- Un examen peut être retrouvé par sujet ou type de question, pas seulement par titre.
- La raison principale d’un résultat est visible et compréhensible.

## Faisabilité

Effort estimatif : moyen pour filtres, pagination et enrichissement; élevé pour la recherche sémantique. Aucun nouveau service n’est requis pour la phase 1.

Priorité recommandée : P2, ou P1 si le volume de catalogue augmente rapidement.
