# 10 — Collaboration et validation éditoriale

## Proposition

Permettre à plusieurs profils d’éditer, commenter, réviser et approuver un livre ou un examen avant sa publication.

## Constat dans l’existant

Un contenu est actuellement rattaché à la collection d’un profil. La publication, la dépublication et les liens au catalogue sont déjà gérés par l’indexeur. Les éditeurs utilisent Version et ETag pour refuser une sauvegarde basée sur une ancienne version. L’identité OpenID fournit le tenant et l’objet immuables.

Ces éléments protègent l’édition individuelle, mais il manque :

- une liste de collaborateurs et leurs droits.
- un état éditorial autre que publié ou non publié.
- des commentaires liés à une section, un chapitre ou une question.
- une approbation formelle avant publication.

## Valeur d’affaires

- Soutenir les équipes de formation, réviseurs et experts de contenu.
- Réduire les échanges hors système et les copies de fichiers.
- Assurer qu’un contenu sensible est approuvé par la bonne personne.
- Conserver la responsabilité de chaque décision éditoriale.

## Flux cible

![Flux de collaboration et validation](assets/10-collaboration-validation.svg)

## Produit minimal viable

1. Ajouter des collaborateurs déjà connus du même tenant.
2. Attribuer les rôles Propriétaire, Éditeur, Réviseur ou Lecteur.
3. Créer des commentaires ancrés sur le contenu et répondre dans un fil.
4. Marquer un commentaire ouvert, résolu ou rouvert.
5. Soumettre une version pour révision.
6. Demander des modifications ou approuver la version exacte.
7. Interdire la publication lorsque la politique exige une approbation valide.
8. Journaliser invitations, changements de rôle, soumissions et décisions.

## Architecture proposée

Créer JbtiEvolution.OraklLearn.Collaboration.Core avec :

- ContentAccessControl : contenu, propriétaire et membres.
- ContentPermission : Read, Edit, Review, Manage et Publish.
- EditorialWorkflow : Draft, InReview, ChangesRequested, Approved et Published.
- ReviewDecision : version, décideur, date et commentaire.
- ContentComment : cible, version, plage ou identifiant fonctionnel, auteur et état.

Conserver ces données dans des documents latéraux au livre ou à l’examen. Les commentaires devraient être séparés par fil ou par lot afin d’éviter qu’un seul gros document devienne un point de concurrence.

## Ancrage des commentaires

Une cible stable doit privilégier les identifiants fonctionnels :

- Book/{bid}/Section/{sectionId}/Chapter/{chapterId}.
- Exam/{eid}/Question/{questionId}.
- champ Title, Summary, Markdown ou Answer.
- position textuelle facultative avec extrait et empreinte de contexte.

Lorsque le texte change, l’interface retrouve d’abord l’identifiant et l’empreinte. Si l’ancre ne peut être retrouvée, le commentaire demeure visible comme détaché au lieu d’être supprimé.

## Intégration proposée

| Couche | Modification |
|---|---|
| Security | Ajouter une autorisation par ressource après l’autorisation OpenID |
| API | CollaborationController et ReviewWorkflowController |
| Éditeurs | Panneau collaborateurs, commentaires et état de validation |
| Indexer | Maintenir l’accès aux contenus dans les collections des collaborateurs |
| Publication | Vérifier la politique et l’approbation de la version courante |
| Historique | Associer commentaires et décisions aux versions de la suggestion 01 |

Routes proposées :

| Méthode | Route |
|---|---|
| GET | /Collaboration/{kind}/{contentId}/members |
| POST | /Collaboration/{kind}/{contentId}/members |
| GET | /Collaboration/{kind}/{contentId}/comments |
| POST | /Collaboration/{kind}/{contentId}/comments |
| POST | /Review/{kind}/{contentId}/submit |
| POST | /Review/{kind}/{contentId}/approve |
| POST | /Review/{kind}/{contentId}/request-changes |

## Règles de gestion

- Une approbation porte sur une version exacte; toute modification la rend périmée.
- Seul le propriétaire peut déléguer Manage ou transférer la propriété.
- Un réviseur ne peut approuver sa propre modification lorsque la séparation des tâches est activée.
- La suppression d’un membre révoque immédiatement son accès aux nouvelles requêtes et SAS.
- Les commentaires ne doivent jamais contenir de jeton d’accès ni d’URI Blob privée.
- La publication conserve son verrou d’intégrité existant.

## Livraison progressive

| Phase | Contenu |
|---|---|
| 1 | Membres, rôles, lecture et édition partagées |
| 2 | Commentaires et historique de décisions |
| 3 | Politiques d’approbation, assignations et échéances |

## Critères d’acceptation

- Un collaborateur retiré ne peut plus obtenir le contenu ni ses médias.
- Deux sauvegardes concurrentes conservent le comportement de conflit actuel.
- Une approbation de la version 5 ne permet pas de publier la version 6.
- Un commentaire détaché reste consultable et repositionnable.
- Toutes les modifications de droits sont auditées.

## Faisabilité

Effort estimatif : élevé. L’identité, les ETag, les collections, l’indexeur et le flux de publication existent, mais l’autorisation doit devenir dépendante de la ressource. L’historique de versions de la suggestion 01 réduit fortement le risque.

Priorité recommandée : P2, après la suggestion 01.
