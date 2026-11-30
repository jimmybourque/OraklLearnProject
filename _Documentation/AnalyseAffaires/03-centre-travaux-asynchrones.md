# 03 — Centre de travaux asynchrones

## Proposition

Créer une page unique qui présente les générations et transformations en attente, actives, terminées, échouées ou annulées, avec accès au détail, relance et annulation contrôlée.

## Constat dans l’existant

Le système possède déjà une fondation robuste :

- TransactionBase fournit identifiant, schéma, état, dates et journaux.
- Chaque demande est persistée dans Blob Storage.
- les files Service Bus séparent les niveaux rapide, modéré et lent.
- MessageProcessorBase applique limites, âge maximal et annulation technique.
- TransactionInbox assure l’idempotence durable.
- les événements du profil relient déjà certaines opérations à leur transaction et à leur trace.

Cependant, chaque écran interroge un point d’état propre à son opération. L’utilisateur perd donc la visibilité lorsqu’il quitte l’écran ou change d’appareil.

## Valeur d’affaires

- Rendre les longs traitements compréhensibles et récupérables.
- Réduire les relances en double et les demandes de soutien.
- Autoriser l’utilisateur à poursuivre sa navigation pendant une génération.
- Donner une base commune aux notifications et aux indicateurs de délai.

## Flux cible

![Flux proposé du centre de travaux](assets/03-centre-travaux.svg)

## Produit minimal viable

1. Enregistrer un résumé de travail au moment où l’API crée une transaction.
2. Afficher les travaux récents avec leur type, titre, état, progression disponible, coût estimé ou réel et dernière mise à jour.
3. Ouvrir le résultat depuis le travail terminé.
4. Relancer un travail échoué à partir d’une copie contrôlée des paramètres.
5. Annuler un travail encore en attente.
6. Demander l’annulation d’un travail actif; le processeur s’arrête à son prochain point sécuritaire.
7. Afficher une notification dans le portail lorsque l’état change.

## Intégration proposée

### Nouveau modèle de lecture

Créer JobSummary dans le projet Types avec :

- JobId identique à l’identifiant métier de la transaction.
- Schema, Label, QueueClass, State et Progress.
- TenantId, ObjectId et UserId d’affichage.
- Created, Started, Updated et Completed.
- ResultKind, ResultId et ResultUrl interne.
- RetryOfJobId, CanRetry, CanCancel et FailureCode.
- EstimatedCost et ActualCost lorsque disponibles.

Le résumé serait stocké sous jobs/{tenantId}/{objectId}/{jobId}.json. Cette structure évite d’énumérer toutes les transactions ou de gonfler UserProfile.

### Points de modification

| Couche | Modification |
|---|---|
| API | Ajouter JobsController et JobStore; créer le résumé avant l’envoi Service Bus |
| Generator.Host | Mettre à jour le résumé lors des transitions de transaction |
| Core | Centraliser la transition transaction et travail afin de conserver des états cohérents |
| Portail | Ajouter Centre de travaux, badge global et notifications dans la page courante |
| Indexer | Optionnellement réparer les résumés désynchronisés durant le contrôle d’intégrité |

Routes proposées :

| Méthode | Route | Usage |
|---|---|---|
| GET | /Jobs?state=active&cursor=... | Liste paginée du profil |
| GET | /Jobs/{id} | État et journaux fonctionnels |
| POST | /Jobs/{id}/retry | Nouvelle transaction liée à l’ancienne |
| POST | /Jobs/{id}/cancel | Marqueur d’annulation idempotent |

### Annulation

Pour un message non démarré, le processeur consulte un marqueur de contrôle avant l’exécution et termine la transaction comme annulée. Pour un travail actif, MessageProcessorBase relie le marqueur à un CancellationToken et les processeurs vérifient le jeton entre les appels coûteux, les chapitres et les lots audio. Une annulation ne doit jamais laisser un livre partiellement publié.

Le premier incrément peut conserver une interrogation HTTP toutes les quelques secondes. Server-Sent Events ou SignalR ne sont pas requis pour offrir la valeur initiale.

## Règles de gestion

- Un utilisateur ne voit que les travaux de son identité tenant et objet.
- Une relance crée toujours un nouvel identifiant et pointe vers RetryOfJobId.
- Les paramètres sensibles et les consignes complètes ne sont pas retournés dans la liste.
- Les états sont monotones, sauf la transition explicite vers annulation demandée.
- Le coût réel est finalisé même lorsqu’un travail échoue après consommation.
- Les résumés terminés suivent une politique de rétention distincte des transactions détaillées.

## Livraison progressive

| Phase | Contenu |
|---|---|
| 1 | Liste unifiée, détail, résultat et notification dans le portail |
| 2 | Relance et annulation des travaux en attente |
| 3 | Annulation coopérative en cours, estimation de fin et indicateurs de progression |

## Critères d’acceptation

- Un travail demeure visible après fermeture du navigateur.
- Un message Service Bus livré deux fois ne crée qu’un résumé de travail.
- Une annulation répétée retourne le même résultat fonctionnel.
- Un travail annulé ne publie aucun contenu incomplet.
- La liste ne nécessite pas de parcourir le conteneur complet des transactions.

## Faisabilité

Effort estimatif : moyen à élevé. La liste unifiée est un effort moyen; l’annulation coopérative demande des points d’arrêt dans les processeurs. La proposition demeure compatible avec Blob Storage et Service Bus.

Priorité recommandée : P1.
