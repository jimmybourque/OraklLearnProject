# 04 — Importation de documents vers un livre éditable

## Proposition

Permettre de téléverser un document DOCX, PDF texte, Markdown ou HTML, puis de le convertir en brouillon de livre structuré que l’utilisateur peut corriger avant de lancer les enrichissements IA.

## Constat dans l’existant

Le système accepte déjà des images dans l’éditeur, possède un modèle Book structuré, un éditeur complet, des transformations de texte et un mécanisme éprouvé de transactions asynchrones. Il ne fournit toutefois pas de parcours pour transformer un document existant en sections et chapitres.

La proposition réutilise :

- [BookEditorController.cs](../../JbtiEvolution.OraklLearn.API/Controllers/BookEditorController.cs) pour la destination éditable.
- [Generator.Host/Processing](../../JbtiEvolution.OraklLearn.Generator.Host/Processing) pour le traitement asynchrone.
- [Connectors.AzureBlob](../../JbtiEvolution.OraklLearn.Connectors.AzureBlob) pour la zone de dépôt temporaire.
- [Generator/Books](../../JbtiEvolution.OraklLearn.Generator/Books) pour les transformations et contrôles de texte.
- les protections existantes contre l’injection de consignes et le contenu Markdown dangereux.

## Valeur d’affaires

- Accélérer la migration de manuels, procédures et formations existantes.
- Réduire la saisie manuelle avant l’utilisation des fonctions IA.
- Ouvrir la solution aux équipes qui possèdent déjà un patrimoine documentaire.
- Créer une porte d’entrée naturelle vers la génération d’examens et la révision.

## Flux cible

![Flux d’importation d’un document](assets/04-importation-documents.svg)

## Produit minimal viable

1. Téléverser un fichier avec validation de taille, extension, type MIME et signature binaire.
2. Extraire le texte, les titres, listes, tableaux simples, images intégrées et liens.
3. Proposer une structure de sections et chapitres.
4. Afficher un aperçu des éléments reconnus et des avertissements.
5. Permettre à l’utilisateur de corriger la structure avant création.
6. Créer un livre brouillon non publié dans sa collection.
7. Conserver la provenance du fichier et un rapport d’importation.

Le PDF numérisé nécessitant de l’OCR, les mises en page complexes et la fidélité parfaite des tableaux sont exclus du premier incrément.

## Architecture proposée

Créer un projet JbtiEvolution.OraklLearn.Import avec les abstractions suivantes :

- IContentExtractor pour sélectionner l’extracteur.
- DocxContentExtractor.
- PdfTextContentExtractor.
- MarkdownContentExtractor.
- HtmlContentExtractor avec assainissement strict.
- DocumentStructureNormalizer pour produire un modèle intermédiaire indépendant du format.
- BookDraftMapper pour convertir ce modèle en Book.

Créer les contrats ImportDocumentMessage, ImportDocumentTransaction et ImportDocumentProcessor en suivant le registre de processeurs déjà utilisé par Generator.Host.

## Intégration proposée

| Couche | Modification |
|---|---|
| API | Ajouter DocumentImportController, créer un SAS de dépôt limité et soumettre la transaction |
| Types | Ajouter les contrats d’importation, le rapport et le modèle intermédiaire |
| Import | Nouveau projet d’extraction sans dépendance au portail |
| Generator.Host | Ajouter le processeur d’importation dans une file modérée |
| Stockage | Conteneur temporaire import-working et rapport lié au brouillon |
| Portail | Assistant téléversement, prévisualisation, correction et confirmation |

Routes proposées :

| Méthode | Route | Usage |
|---|---|---|
| POST | /DocumentImport/uploads | Créer une autorisation de dépôt limitée |
| POST | /DocumentImport | Soumettre le fichier déposé |
| GET | /DocumentImport/{transactionId}/state | État et avertissements |
| POST | /DocumentImport/{transactionId}/confirm | Créer le brouillon après validation |

## Sécurité et intégrité

- Ne jamais faire confiance à l’extension ni au type MIME fourni par le navigateur.
- Refuser les archives récursives, macros, objets incorporés actifs et HTML exécutable.
- Limiter la taille, le nombre de pages, le nombre d’images et le temps d’extraction.
- Traiter le texte extrait comme une donnée non fiable, jamais comme une consigne système.
- Passer tout enrichissement IA par PromptInjectionProjection et RequestChat.
- Supprimer automatiquement les fichiers temporaires selon la politique de rétention.
- Ne créer le livre qu’après une confirmation idempotente.

## Livraison progressive

| Phase | Contenu |
|---|---|
| 1 | Markdown, HTML assaini et DOCX texte |
| 2 | PDF texte, images intégrées et tableaux simples |
| 3 | OCR optionnel, import par lot et connecteurs SharePoint ou URL approuvée |

## Critères d’acceptation

- Un document importé ne peut contenir ni script ni lien de fichier local actif.
- Les titres reconnus sont modifiables avant la création du livre.
- Une confirmation répétée ne crée pas plusieurs livres.
- Le rapport indique les pages, images ou structures ignorées.
- Le brouillon créé s’ouvre immédiatement dans l’éditeur existant.

## Faisabilité

Effort estimatif : élevé, mais découpable par format. La solution possède déjà les mécanismes de dépôt Blob, transaction, traitement, modèle de livre et édition. Le nouveau projet isole les bibliothèques d’extraction du reste de l’application.

Priorité recommandée : P1 pour DOCX et Markdown, P2 pour les autres formats.
