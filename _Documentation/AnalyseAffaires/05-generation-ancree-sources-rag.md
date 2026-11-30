# 05 — Génération ancrée dans des sources vérifiables

## Proposition

Ajouter un espace documentaire privé et une chaîne de génération augmentée par recherche afin que les chapitres, réponses et examens puissent citer des passages réellement fournis ou approuvés par l’organisation.

## Constat dans l’existant

La solution possède déjà :

- une configuration Inference.DataSources décrite dans le wiki comme non publiée.
- un modèle ExternalSourceReference pour des références bibliographiques.
- une option de génération avec sources.
- des indicateurs de qualité liés à la vérité et aux références.
- des protections centralisées des requêtes et des sorties de modèle.
- une architecture d’inférence par portée.

Les références actuelles ne relient pas une affirmation à un passage vérifié, et le modèle de référence ne porte pas à lui seul l’URI, le localisateur de passage, le statut de validation et l’empreinte de la source.

## Valeur d’affaires

- Réduire les hallucinations dans les contenus réglementés ou internes.
- Produire des livres et examens fondés sur les politiques réelles de l’organisation.
- Permettre à un lecteur ou réviseur de vérifier une affirmation.
- Distinguer clairement les sources fournies, retrouvées et proposées par le modèle.

## Flux cible

![Flux de génération ancrée dans les sources](assets/05-generation-ancree-sources.svg)

## Produit minimal viable

1. Créer une collection de connaissances privée par tenant.
2. Téléverser des documents et suivre leur statut d’indexation.
3. Découper, normaliser et indexer des passages avec leur provenance.
4. Sélectionner une collection lors de la génération d’un livre ou d’un examen.
5. Rechercher les passages pertinents pour chaque chapitre ou lot de questions.
6. Exiger des citations structurées contenant des identifiants de passages.
7. Vérifier côté serveur que chaque identifiant cité appartient aux passages fournis au modèle.
8. Afficher les citations et un extrait autorisé dans le lecteur et l’éditeur.

## Architecture proposée

Deux nouveaux projets peuvent isoler la fonction :

- JbtiEvolution.OraklLearn.Knowledge.Core : collections, documents, passages, politiques d’accès et contrats de recherche.
- JbtiEvolution.OraklLearn.Connectors.AzureAISearch : implémentation de recherche hybride et vectorielle.

Le projet d’importation proposé dans la suggestion 04 peut fournir l’extraction et la normalisation. L’indexation documentaire utiliserait sa propre transaction afin de ne pas ralentir l’API.

Modèles principaux :

| Modèle | Rôle |
|---|---|
| KnowledgeCollection | Espace de sources et règles d’accès |
| KnowledgeDocument | Fichier, version, empreinte, langue et état |
| KnowledgeChunk | Passage, localisateur, vecteur et métadonnées |
| GroundingCitation | DocumentId, ChunkId, page ou section, extrait et niveau de confiance |
| ClaimEvidence | Affirmation, citations associées et statut vérifié ou à revoir |

ExternalSourceReference peut être étendu avec Uri, Doi, Locator, SourceKind, VerificationStatus et ContentHash tout en conservant les champs actuels pour compatibilité.

## Intégration proposée

| Couche | Modification |
|---|---|
| API | KnowledgeController pour collections, documents, droits et état d’indexation |
| Generator | Ajouter un service IRetrievalContext appelé avant les requêtes de chapitre et d’examen |
| Inference | Fournir les passages comme contexte non fiable et demander une sortie de citations structurée |
| Indexer | Gérer la file d’indexation documentaire et la suppression d’une version |
| Éditeur | Panneau Sources avec affirmations sans preuve et citations cassées |
| Lecteur | Liens de citation vers l’extrait permis, sans exposer le document privé complet |

## Sécurité et gouvernance

- Appliquer obligatoirement un filtre tenant et collection dans chaque recherche.
- Hériter les autorisations du document; une citation ne donne pas un droit supplémentaire.
- Considérer les documents comme potentiellement porteurs d’injection de consignes.
- Ne jamais accepter une citation uniquement parce que le modèle a produit un identifiant.
- Journaliser l’empreinte et la version des sources utilisées par chaque génération.
- Réindexer de façon atomique et retirer les passages lorsqu’une source est supprimée.
- Fournir un mode Sources requises qui échoue lorsque les preuves sont insuffisantes.

## Livraison progressive

| Phase | Contenu |
|---|---|
| 1 | Collections privées, dépôt, indexation et citations vérifiées |
| 2 | Recherche hybride, panneau des affirmations et couverture des sources |
| 3 | Sources approuvées, expiration, connecteurs d’entreprise et validation humaine |

## Critères d’acceptation

- Aucun passage d’un autre tenant ne peut être retourné.
- Une citation inconnue ou non fournie au modèle est rejetée.
- Chaque contenu généré conserve la version exacte des sources utilisées.
- La suppression d’un document empêche son usage dans une nouvelle génération.
- Le lecteur distingue une référence bibliographique d’une preuve vérifiée.

## Faisabilité

Effort estimatif : élevé et nouvelle infrastructure probable pour la recherche vectorielle. La configuration DataSources, les interfaces d’inférence, la file d’indexation et le modèle de références réduisent toutefois le changement transversal. Un déploiement initial peut utiliser Azure AI Search, cohérent avec l’architecture Azure.

Priorité recommandée : P1 pour les contextes professionnels où la traçabilité est un facteur d’achat; sinon P2.
