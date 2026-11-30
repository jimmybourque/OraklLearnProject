# Registre des suggestions fonctionnelles

## Lecture du tableau

- P1 : à considérer dans la prochaine tranche de feuille de route.
- P2 : à préparer après les fondations ou selon le segment de clientèle.
- Moyen : extension de composants existants sans nouvelle infrastructure majeure.
- Élevé : plusieurs projets ou flux transversaux, nouvelle infrastructure possible.

![Ordonnancement recommandé des suggestions](assets/roadmap-suggestions.svg)

## Liste priorisée

| No | Suggestion | Besoin couvert | Valeur attendue | Priorité | Effort | Dépendances ou accélérateurs |
|---:|---|---|---|:---:|:---:|---|
| 01 | [Historique, comparaison et restauration](01-historique-versions-restauration.md) | Sécuriser les modifications de livres et examens | Confiance, audit, récupération | P1 | Moyen | Aucune; accélère 10 |
| 02 | [Modèles de génération et guides éditoriaux](02-modeles-profils-generation.md) | Réutiliser et normaliser les paramètres | Rapidité, cohérence, adoption | P1 | Moyen | Configuration existante |
| 03 | [Centre de travaux asynchrones](03-centre-travaux-asynchrones.md) | Suivre, relancer et annuler les traitements | Transparence, moins de doublons, soutien simplifié | P1 | Moyen à élevé | Transactions, Service Bus; accélère 08 et 09 |
| 04 | [Importation de documents](04-importation-documents.md) | Transformer le patrimoine DOCX, PDF, Markdown ou HTML | Migration et acquisition de contenu | P2, ou P1 si migration prioritaire | Élevé | Nouveau projet Import; accélère 05 |
| 05 | [Génération ancrée dans des sources](05-generation-ancree-sources-rag.md) | Relier les affirmations à des preuves | Fiabilité, conformité, différenciation | P2, ou P1 en contexte réglementé | Élevé | 04 utile; moteur de recherche vectorielle |
| 06 | [Recherche enrichie du catalogue](06-recherche-catalogue-enrichie.md) | Filtrer, paginer et recommander les contenus | Découverte, réutilisation, baisse des générations redondantes | P2 | Moyen puis élevé | Phase 1 autonome; 05 utile pour le sémantique |
| 07 | [Planificateur de révision adaptatif](07-planificateur-revision-adaptatif.md) | Organiser la révision dans le temps | Rétention, engagement, progression | P1 si apprentissage stratégique | Moyen | GRAD et historiques existants |
| 08 | [Export EPUB 3 et LMS](08-export-epub-lms.md) | Diffuser hors portail et vers les LMS | Portabilité, accessibilité, marché entreprise | P2 | Moyen puis élevé | Interfaces de rendu; 03 utile |
| 09 | [Console opérationnelle et financière](09-console-operationnelle-administration.md) | Consolider santé, délais, erreurs et coûts | Exploitabilité et maîtrise budgétaire | P1 | Moyen | 03 recommandé pour la projection des travaux |
| 10 | [Collaboration et validation éditoriale](10-collaboration-validation-editoriale.md) | Faire réviser et approuver à plusieurs | Gouvernance, équipes, audit | P2 | Élevé | 01 fortement recommandé |
| 11 | [Routage d’inférence multifournisseur](11-routage-inference-multifournisseur.md) | Optimiser disponibilité, coût et qualité | Résilience et contrôle des dépenses | P2, ou P1 si SLA critique | Moyen puis élevé | Interfaces Inference existantes; 09 pour les mesures |

## Ordonnancement recommandé

### Vague A — Réduire le risque et rendre le système observable

1. Historique et restauration.
2. Modèles de génération.
3. Centre de travaux.
4. Console opérationnelle construite sur la projection des travaux.

Cette vague protège les contenus, améliore immédiatement l’expérience des générations longues et rend les vagues suivantes mesurables.

### Vague B — Étendre les usages

1. Planificateur de révision.
2. Importation DOCX et Markdown.
3. Export EPUB 3.
4. Première version du routeur avec plusieurs déploiements compatibles.

Ces incréments peuvent être livrés indépendamment une fois les conventions de version, travail et mesure établies.

### Vague C — Différencier l’offre entreprise

1. Sources privées et citations vérifiées.
2. Recherche sémantique et recommandations.
3. Collaboration et approbation.
4. Paquet LMS et second fournisseur d’inférence selon la demande.

## Matrice valeur et faisabilité

| Catégorie | Suggestions |
|---|---|
| Gains rapides structurants | 01, 02, 03, 07 et 09 |
| Expansion de marché | 04, 08 et 10 |
| Différenciation par la confiance | 05 |
| Découverte et réutilisation | 06 |
| Résilience et optimisation de coût | 11 |

## Recommandations transversales

Chaque suggestion devrait inclure dans sa définition de terminé :

- tests unitaires du nouveau cœur métier.
- tests d’intégration Blob Storage et Service Bus lorsque le flux les utilise.
- version de schéma et migration des documents JSON.
- autorisation fondée sur TenantId et ObjectId.
- journal d’audit sans contenu sensible.
- métriques de coût, durée, succès et abandon.
- activation progressive par fonctionnalité ou tenant.
- mise à jour coordonnée du répertoire _WIKI.

Les premiers projets de tests à ajouter à la solution devraient couvrir GRAD et les échéances, la concurrence des versions, les transitions de travaux, les extracteurs de documents, la validation des citations et les règles de repli d’inférence.

## Indicateurs de portefeuille

| Objectif | Indicateur proposé |
|---|---|
| Fiabilité éditoriale | restaurations réussies, conflits évités, taux d’erreurs de sauvegarde |
| Productivité | délai entre création de demande et publication |
| Exploitabilité | délai de détection, taux d’échec et âge des files |
| Maîtrise financière | coût moyen par livre, examen et heure audio |
| Apprentissage | questions dues traitées et rétention à 30 jours |
| Réutilisation | recherches aboutissant à un lien de catalogue plutôt qu’à une nouvelle génération |
| Confiance | couverture des affirmations par des citations vérifiées |

La base factuelle ayant conduit à ce registre est décrite dans [00-analyse-solution-existante.md](00-analyse-solution-existante.md).
