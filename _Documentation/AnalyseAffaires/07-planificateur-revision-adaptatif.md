# 07 — Planificateur de révision adaptatif

## Proposition

Transformer les projets de révision en plan quotidien : prochaines questions à revoir, charge prévue, objectif hebdomadaire, progression et export de calendrier.

## Constat dans l’existant

Le projet [RevisionProject.Core](../../JbtiEvolution.OraklLearn.RevisionProject.Core) possède déjà les éléments les plus coûteux :

- historique de réponses par question.
- score correct, partiellement correct, incorrect ou ignoré.
- algorithme GRAD qui déplace les questions entre compartiments.
- sélection prioritaire des compartiments les plus faibles.
- niveaux d’effort configurables.
- sessions, taux de succès et recommandations de chapitres.

Le système décide quelles questions présenter dans une session, mais ne calcule pas encore quand chaque question doit revenir ni quelle charge proposer un jour donné.

## Valeur d’affaires

- Transformer une fonction de pratique ponctuelle en habitude d’apprentissage.
- Augmenter la rétention et le taux de retour dans le portail.
- Donner une prévision réaliste de l’effort restant.
- Valoriser les livres et examens comme parcours cohérent.

## Flux cible

![Flux du planificateur de révision](assets/07-planificateur-revision.svg)

## Produit minimal viable

1. Calculer NextReviewAt pour chaque question après une réponse.
2. Présenter un tableau Aujourd’hui avec les projets dus et le nombre de questions.
3. Permettre un objectif en minutes ou en questions par jour.
4. Répartir la charge lorsque trop de questions deviennent dues le même jour.
5. Autoriser Reporter à demain sans considérer la question comme répondue.
6. Afficher progression, jours actifs et respect de l’objectif.
7. Exporter les séances prévues au format iCalendar.

## Évolution de GRAD

Le compartiment demeure la mesure de maîtrise. Une table configurable le transforme en intervalle :

| Compartiment | Intervalle initial indicatif |
|---|---|
| inférieur ou égal à 0 | même jour ou lendemain |
| 1 | 2 jours |
| 2 | 4 jours |
| 3 | 7 jours |
| 4 | 14 jours |
| 5 et plus | intervalle croissant avec plafond |

Les valeurs doivent être configurables dans RevisionSettings et validées avec des données réelles. Une mauvaise réponse réduit l’intervalle; une réponse correcte consécutive l’allonge. Le niveau d’effort limite le nombre de questions dues sélectionnées, sans masquer leur retard.

## Modifications proposées

| Couche | Modification |
|---|---|
| Modèles | Ajouter NextReviewAt, LastReviewedAt, CurrentIntervalDays et LapseCount à RevisionQuestionKpi |
| RevisionProject.Core | Ajouter ReviewScheduleCalculator séparé de GRAD |
| API | Ajouter une synthèse quotidienne et des préférences de plan |
| Portail | Nouvelle vue Aujourd’hui dans le module de révision |
| Export | Générer un fichier ICS à partir des projections de charge |
| Administration | Configurer les intervalles, plafonds et limites d’objectif |

Routes proposées :

| Méthode | Route |
|---|---|
| GET | /RevisionProject/plan/today |
| GET | /RevisionProject/plan?from=...&to=... |
| PUT | /RevisionProject/plan/preferences |
| POST | /RevisionProject/{projectId}/questions/{questionKey}/defer |
| GET | /RevisionProject/plan/calendar.ics |

Toutes les dates de calcul doivent être conservées en UTC. Le fuseau utilisateur sert uniquement à déterminer les limites de sa journée et à afficher les échéances.

## Mesures de succès

- taux de jours où l’objectif est atteint.
- proportion des questions répondues à l’échéance.
- évolution du succès après 7, 30 et 90 jours.
- nombre moyen de questions en retard.
- retour hebdomadaire des utilisateurs ayant activé un plan.

## Livraison progressive

| Phase | Contenu |
|---|---|
| 1 | Échéances, vue Aujourd’hui et objectif quotidien |
| 2 | Projection de charge, report et calendrier ICS |
| 3 | Rappels par canal autorisé et optimisation des intervalles par cohorte |

## Critères d’acceptation

- Une question correcte obtient une échéance future déterministe selon sa maîtrise.
- Une question incorrecte revient plus tôt sans créer de doublon.
- Changer de fuseau ne modifie pas l’historique UTC.
- Le nombre proposé respecte l’objectif tout en signalant le retard réel.
- Une session existante demeure utilisable sans activer le planificateur.

## Faisabilité

Effort estimatif : moyen. La persistance, les historiques et la sélection adaptative existent. Le calcul d’échéance doit être isolé et couvert par des tests déterministes, particulièrement autour des fuseaux, des changements d’heure et des réponses consécutives.

Priorité recommandée : P1 si l’apprentissage récurrent est un axe produit, sinon P2.
