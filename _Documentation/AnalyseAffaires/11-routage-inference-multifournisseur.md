# 11 — Routage d’inférence, repli et budgets par portée

## Proposition

Permettre à l’administration de définir plusieurs déploiements ou fournisseurs d’inférence par portée et de choisir automatiquement selon la qualité, le coût, la disponibilité et la latence.

## Constat dans l’existant

Le projet [Inference](../../JbtiEvolution.OraklLearn.Inference) expose déjà des interfaces distinctes pour le chat standard, le contenu long, la révision, la modération, l’audio, la transcription, l’image et l’orthographe. La configuration associe déjà API, modèle, délai et source de données à chaque portée.

Dans [InferenceScopes.cs](../../JbtiEvolution.OraklLearn.Generator.Host/Processing/_framework/InferenceScopes.cs), l’hôte vérifie cependant directement la classe OpenAIClient et construit cette implémentation pour chaque portée. L’abstraction existe donc au niveau des capacités, mais pas encore au niveau de la création, du routage et du repli.

## Valeur d’affaires

- Continuer les traitements lors d’une panne limitée à un déploiement.
- Réserver les modèles coûteux aux tâches qui en ont besoin.
- Appliquer un budget différent au texte, aux images et à l’audio.
- Comparer coût, qualité et délai avec des données réelles.
- Réduire la dépendance à une seule implémentation.

## Flux cible

![Flux de routage de l’inférence](assets/11-routage-inference.svg)

## Produit minimal viable

Commencer par plusieurs déploiements compatibles avec le connecteur actuel :

1. Définir une liste ordonnée de candidats par portée.
2. Estimer le coût avant sélection lorsque les unités sont connues.
3. Ignorer un candidat dont le circuit est temporairement ouvert.
4. Retenter selon la politique existante, puis utiliser le candidat suivant uniquement pour les erreurs autorisées.
5. Tracer candidat, modèle, raison de sélection, durée, unités et coût.
6. Définir un plafond par transaction et par jour.
7. Afficher l’état et l’usage par candidat dans la console d’administration.

L’ajout d’un fournisseur possédant un contrat différent devient une phase ultérieure, après stabilisation du routeur.

## Architecture proposée

Créer JbtiEvolution.OraklLearn.Inference.Routing avec :

- IInferenceClientFactory.
- IInferenceRouter.
- InferenceCandidate.
- InferenceRoutingPolicy.
- InferenceAttemptResult.
- CircuitStateStore.
- CostEstimator.

InferenceScopes demanderait au routeur une capacité par portée au lieu de connaître OpenAIClient. Chaque connecteur enregistrerait ses fabriques dans l’injection de dépendances.

Exemple de politique fonctionnelle :

| Champ | Usage |
|---|---|
| Strategy | QualityFirst, CostFirst, LatencyFirst ou Balanced |
| Candidates | API, modèle, priorité et capacités |
| MaxEstimatedCost | plafond avant soumission |
| FallbackOn | codes comme limitation, indisponibilité ou capacité absente |
| NoFallbackOn | modération, validation, budget et erreur fonctionnelle |
| CircuitWindow | seuil, durée et délai de réouverture |

## Gestion prudente du repli

Un délai dépassé ne signifie pas toujours que le fournisseur n’a rien consommé. Le routeur doit distinguer :

- erreur avant envoi : repli sûr.
- refus explicite ou limitation : repli généralement sûr.
- délai après acceptation potentielle : repli configurable avec risque de double coût.
- sortie invalide : une nouvelle tentative sur le même candidat peut être préférable.
- modération ou budget refusé : aucun repli.

La transaction conserve toutes les tentatives, mais les réponses partielles et les secrets ne sont pas exposés au portail.

## Intégration proposée

| Couche | Modification |
|---|---|
| Inference | Ajouter les abstractions de fabrique et de routeur |
| Generator.Host | Remplacer la construction conditionnelle dans InferenceScopes |
| OpenAI | Enregistrer OpenAIClient comme fabrique de capacités |
| Types.Configuring | Ajouter candidats, stratégies, budgets et règles de repli |
| Core | Stocker l’état de circuit partagé avec durée de vie courte |
| AdminAPI | Afficher santé, coût et sélection par portée |

## Livraison progressive

| Phase | Contenu |
|---|---|
| 1 | Plusieurs API ou déploiements OpenAI, routeur et traces |
| 2 | Stratégies de coût, budgets et circuits distribués |
| 3 | Deuxième connecteur fournisseur et comparaison contrôlée |

## Critères d’acceptation

- Une portée sans candidat compatible échoue avant de consommer un travail.
- Un refus de modération ne provoque jamais un repli.
- La trace permet de rapprocher chaque tentative de son coût.
- Un circuit ouvert évite le candidat sans bloquer les autres.
- Une transaction respecte son plafond même après plusieurs tentatives.

## Faisabilité

Effort estimatif : moyen pour plusieurs déploiements du même connecteur, élevé pour plusieurs fournisseurs. La séparation actuelle des interfaces par capacité et la configuration par portée constituent une base favorable.

Priorité recommandée : P2, mais P1 si la disponibilité ou le coût d’inférence est une contrainte contractuelle.
