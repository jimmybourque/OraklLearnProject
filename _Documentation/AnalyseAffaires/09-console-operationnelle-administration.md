# 09 — Console opérationnelle et financière

## Proposition

Ajouter au portail d’administration une vue consolidée de la santé du service : files, traitements, erreurs, instances, intégrité, consommation de jetons et coûts.

## Constat dans l’existant

AdminAPI permet déjà de consulter et modifier les profils, crédits, coûts par opération, collections, traces et résultats de recherche. Les transactions enregistrent leurs dates, états et journaux. Les hôtes appliquent des limites par processeur et suivent les ressources. L’indexeur gère les verrous et l’intégrité.

Ces données sont disponibles, mais réparties entre profils, transactions, traces, files et fichiers d’instance. Leur consultation individuelle ne répond pas rapidement à des questions comme :

- Quels traitements dépassent leur délai habituel?
- Une file accumule-t-elle du retard?
- Quel processeur échoue le plus?
- Quel modèle ou type d’opération consomme le budget?
- Le dernier contrôle d’intégrité a-t-il trouvé des écarts?

## Valeur d’affaires

- Réduire le temps de détection et de diagnostic.
- Maîtriser les coûts d’inférence.
- Objectiver les décisions de capacité.
- Donner au soutien une vue fonctionnelle sans accès direct au stockage.

## Produit minimal viable

1. Cartes de santé : travaux en attente, actifs, échoués et expirés.
2. Durées médianes et au 95e percentile par processeur.
3. Âge du plus ancien message et nombre de messages actifs ou en lettre morte.
4. État des instances et dernier signal de présence.
5. Résultat et date du dernier contrôle d’intégrité.
6. Jetons, images, audio et coût agrégés par jour, opération, modèle et tenant.
7. Navigation d’un indicateur vers la transaction et sa trace.
8. Export CSV des agrégats, sans consigne utilisateur ni contenu généré.

## Architecture proposée

Éviter de calculer les tableaux de bord en parcourant tous les blobs à chaque requête. Ajouter une projection opérationnelle mise à jour lors des transitions :

- OperationsDailyAggregate par date, processeur, modèle et tenant.
- ProcessorHealthWindow pour les délais et codes d’erreur.
- IntegrityRunSummary.
- InstanceHealthSummary.

Les agrégats peuvent demeurer dans Blob Storage et être protégés par ETag ou verrou distribué. Si le volume devient élevé, une base analytique pourra être évaluée ultérieurement sans changer les contrats du tableau de bord.

## Intégration proposée

| Couche | Modification |
|---|---|
| Generator.Host | Émettre une mesure structurée à chaque fin de traitement |
| OpenAI | Normaliser usage, modèle, portée, durée et coût dans IncomeUsage |
| Indexer | Consolider les mesures et publier le dernier rapport d’intégrité |
| AdminAPI | Ajouter OperationsController et les autorisations dédiées |
| Portail Admin | Tableaux, filtres temporels, seuils et accès au détail |
| Service Bus | Lire les métriques d’administration sans exposer les chaînes de connexion au navigateur |

Routes proposées :

| Méthode | Route |
|---|---|
| GET | /Operations/summary?from=...&to=... |
| GET | /Operations/processors |
| GET | /Operations/queues |
| GET | /Operations/instances |
| GET | /Operations/integrity |
| GET | /Operations/costs?groupBy=operation |

## Alertes

La première version peut afficher des seuils colorés. Une phase suivante peut notifier un canal administrateur lorsque :

- l’âge du plus ancien message dépasse le seuil de sa classe de file.
- le taux d’échec dépasse un pourcentage sur une fenêtre minimale.
- une instance cesse d’émettre son signal.
- le budget quotidien ou mensuel est dépassé.
- un contrôle d’intégrité échoue.

Les actions destructrices comme purger une file, rejouer une lettre morte ou modifier un solde doivent rester séparées, auditées et soumises à une autorisation plus forte.

## Critères d’acceptation

- L’ouverture du tableau de bord ne parcourt pas tout le conteneur de transactions.
- Chaque total peut être rapproché des travaux sources.
- Les coûts agrégés utilisent la même unité et le même profil de tarification que la facturation.
- Les rôles non administrateurs ne peuvent accéder à aucune donnée consolidée.
- Le tableau distingue absence de données, métrique périmée et état sain.

## Faisabilité

Effort estimatif : moyen. La majorité des signaux existent. Le travail porte sur leur normalisation, l’agrégation incrémentale et l’interface. Le modèle de travaux de la suggestion 03 peut devenir la source principale des statistiques de traitements.

Priorité recommandée : P1 pour l’exploitabilité.
