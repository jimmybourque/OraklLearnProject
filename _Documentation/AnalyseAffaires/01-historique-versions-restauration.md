# 01 — Historique, comparaison et restauration des contenus

## État

Fonction implantée le 31 août 2026 pour les livres et les examens.

Le premier incrément couvre :

- création automatique d’un instantané immuable avant le remplacement d’une version courante validée.
- liste des 100 versions antérieures les plus récentes.
- consultation résumée d’une version.
- comparaison structurée entre deux versions historiques ou avec la version courante.
- restauration d’une ancienne version comme nouvelle version courante.
- interface commune dans les éditeurs de livres et d’examens.
- protection contre la restauration sur une version courante devenue périmée.

![Flux implanté de sauvegarde et de restauration](assets/01-historique-versions.svg)

## Valeur d’affaires

- Réduire le risque de perte lors d’une réécriture assistée par IA.
- Donner confiance aux auteurs avant l’utilisation des outils de restructuration et d’expansion.
- Faciliter l’audit d’un contenu avant sa publication.
- Préparer les fonctions futures de collaboration et d’approbation.

## Comportement fonctionnel

### Sauvegarde

Lorsque l’éditeur soumet une modification valide :

1. L’API vérifie l’identité, l’accès, la langue, les politiques de contenu et le numéro de version comme auparavant.
2. La version courante est enregistrée une seule fois comme instantané immuable.
3. Le flux de sauvegarde existant reprend : médias du livre, incrément de version, puis écriture du document courant.
4. Une nouvelle tentative portant sur la même version réutilise l’instantané déjà présent.

Un rejet de validation ou un conflit de version survient avant la création de l’instantané.

### Consultation

Le bouton ↶ ajouté à la barre des deux éditeurs ouvre un panneau Historique des versions. Il affiche :

- numéro de version.
- titre de l’époque.
- auteur de la sauvegarde.
- date UTC affichée dans la langue du portail.
- raison : sauvegarde ou instantané avant restauration.
- état publié au moment de la capture.

### Comparaison

Une version historique peut être comparée à la version courante. L’API retourne une liste de différences avec un chemin fonctionnel et un type Added, Removed ou Modified.

Avant l’appel, une confirmation intégrée précise que la comparaison utilise la version courante sauvegardée et exclut les modifications locales non sauvegardées. L’utilisateur peut poursuivre avec **Comparer** ou annuler.

Pour un livre, la comparaison couvre :

- informations d’auteur, langue, titre, sommaire, mots-clés et image de couverture.
- ajout, retrait, ordre, index ou modification des sections et chapitres, incluant l’introduction et la conclusion.
- titres, textes, résumés, contenus associés, contenus préoptimisés, images, temps de lecture, quiz et références externes.
- toutes les propriétés audio sont volontairement exclues : audio du livre, du sommaire, du titre, des sections et chapitres, segments audio et synchronisation.

Pour un examen, elle couvre :

- titre, compte à rebours et barème.
- ajout, retrait ou modification des questions.

### Restauration

La restauration demande le numéro de la version courante attendue :

1. Le panneau utilise la version courante retournée par l’API d’historique, et non une éventuelle version périmée conservée par l’éditeur.
2. Une boîte intégrée remplace les alertes natives. L’utilisateur doit cocher la confirmation de restauration et, lorsque l’éditeur contient des changements, la confirmation de leur abandon.
3. Après confirmation, le panneau d’historique se ferme et une barre de progression bloque les interactions pendant toute la restauration et le rechargement.
4. Si le contenu a changé entre le chargement de l’historique et la restauration, l’API retourne HTTP 409.
5. L’API capture la version courante avant toute restauration.
6. Le contenu historique est chargé et son identifiant est validé.
7. Il reçoit le numéro courant plus un.
8. Il remplace le document éditable courant.
9. Le client lit le nouveau numéro de version retourné par la restauration.
10. L’éditeur rappelle sa fonction régulière de chargement (`loadBook` ou `loadExam`) avec cette version attendue.
11. Ce rechargement contourne le cache HTTP, valide que la réponse correspond à la version attendue, puis reconstruit l’écran et le cache de session avant de retirer la barre bloquante.

Après une sauvegarde réussie, les deux éditeurs incrémentent aussi leur version locale. Cela maintient le modèle affiché au même numéro que le document courant persisté.

La restauration ne publie et ne dépublie jamais un contenu. Elle ne détruit aucune version antérieure.

## Architecture organique

La fonction reste dans JbtiEvolution.OraklLearn.API et ne crée ni projet, ni conteneur Blob, ni dépendance externe.

| Composant | Responsabilité |
|---|---|
| [ContentRevisionController.cs](../../JbtiEvolution.OraklLearn.API/Controllers/ContentRevisionController.cs) | Routes de liste, détail, comparaison et restauration pour les deux types de contenu |
| [ContentRevisionStore.cs](../../JbtiEvolution.OraklLearn.API/Services/ContentRevisionStore.cs) | Nommage, écriture immuable, lecture, liste et écriture du contenu restauré |
| [ContentRevisionComparer.cs](../../JbtiEvolution.OraklLearn.API/Services/ContentRevisionComparer.cs) | Différences structurées des modèles Book et Exam |
| [ContentRevision.cs](../../JbtiEvolution.OraklLearn.API/Models/_Common/ContentRevision.cs) | Contrats JSON et types de différences |
| [BookEditorController.cs](../../JbtiEvolution.OraklLearn.API/Controllers/BookEditorController.cs) | Petit crochet de création d’instantané avant la sauvegarde existante |
| [ExamEditorController.cs](../../JbtiEvolution.OraklLearn.API/Controllers/ExamEditorController.cs) | Petit crochet de création d’instantané avant la sauvegarde existante |
| [content-history.js](../../JbtiEvolution.OraklLearn.API/wwwroot/common/content-history.js) | Composant partagé de liste, comparaison et restauration |
| [content-history.css](../../JbtiEvolution.OraklLearn.API/wwwroot/common/content-history.css) | Présentation adaptative du panneau |
| [bookeditor.html](../../JbtiEvolution.OraklLearn.API/wwwroot/bookeditor.html) | Chargement du composant et bouton d’historique |
| [exameditor.html](../../JbtiEvolution.OraklLearn.API/wwwroot/exameditor.html) | Chargement du composant et bouton d’historique |

Les contrôleurs d’édition conservent leurs routes, DTO, validations, caches et méthodes d’écriture. Les nouvelles routes sont regroupées dans un contrôleur séparé afin de réduire le changement apporté au code existant.

## Stockage

Les instantanés utilisent le conteneur catalogue actuel.

| Contenu | Chemin |
|---|---|
| Livre | {bid}/revisions/book/{version sur 10 chiffres}.json |
| Examen | {eid}/revisions/exam/{version sur 10 chiffres}.json |

Exemple :

    8b383930-1e49-44c8-8711-8ffcb12d915f/revisions/book/0000000004.json

Le préfixe commence par l’identifiant du contenu. La suppression existante par préfixe supprime ainsi également son historique, sans modification du flux de suppression.

Chaque document contient :

| Champ | Description |
|---|---|
| metadata.version | Version capturée |
| metadata.createdUtc | Date UTC de capture |
| metadata.userId | Identifiant d’affichage de l’auteur |
| metadata.title | Titre au moment de la capture |
| metadata.reason | Save ou BeforeRestore |
| metadata.restoredFromVersion | Source d’une restauration, lorsque pertinente |
| metadata.wasPublished | État de publication lors de la capture |
| content | Modèle Book ou Exam complet de cette version |

L’écriture utilise overwrite=false. Si l’instantané existe déjà, il est réutilisé; aucune version historique n’est remplacée.

## API implantée

### Livres

| Méthode | Route | Réponse |
|---|---|---|
| GET | /BookEditor/book/{bid}/versions | Version courante et liste des instantanés |
| GET | /BookEditor/book/{bid}/versions/{version} | Métadonnées et contenu de la version |
| GET | /BookEditor/book/{bid}/compare?fromVersion=4&toVersion=7 | Différences structurées |
| POST | /BookEditor/book/{bid}/versions/{version}/restore | Nouvelle version issue de la restauration |

### Examens

| Méthode | Route | Réponse |
|---|---|---|
| GET | /ExamEditor/exam/{eid}/versions | Version courante et liste des instantanés |
| GET | /ExamEditor/exam/{eid}/versions/{version} | Métadonnées et contenu de la version |
| GET | /ExamEditor/exam/{eid}/compare?fromVersion=4&toVersion=7 | Différences structurées |
| POST | /ExamEditor/exam/{eid}/versions/{version}/restore | Nouvelle version issue de la restauration |

Corps d’une restauration :

    {
      "expectedVersion": 7
    }

Réponse :

    {
      "version": 8,
      "restoredFromVersion": 4
    }

## Autorisation et intégrité

- Toutes les routes exigent l’authentification existante.
- L’accès est validé avec les mêmes règles de collection que les éditeurs actuels.
- L’identité et la langue sont validées avant la lecture de l’historique.
- L’identifiant contenu dans l’instantané doit correspondre à celui de la route.
- Une restauration périmée retourne HTTP 409 et n’écrit rien.
- La version courante est capturée avant son remplacement.
- Une version restaurée obtient toujours un nouveau numéro.
- La publication demeure une opération séparée.

## Limites connues

- Les documents JSON sont versionnés; les octets des images et fichiers audio ne sont pas dupliqués. Une URI historique peut donc désigner un média remplacé au même chemin.
- La liste retourne au maximum 100 instantanés. Les fichiers plus anciens demeurent stockés.
- La rétention utilise actuellement celle du conteneur catalogue; aucune politique propre à l’historique n’est exposée.
- Les comparaisons de listes sont positionnelles. Un déplacement peut apparaître comme plusieurs modifications.
- L’interface compare une version historique à la version courante. L’API accepte deux versions historiques.
- Les étiquettes de version, commentaires, approbations et consultation administrative ne font pas partie de cet incrément.
- Le contrôle de concurrence de la restauration repose sur le numéro de version, conformément aux éditeurs actuels. Une migration future vers une écriture conditionnelle ETag renforcerait l’atomicité.

## Validation effectuée

| Couche | Validation | Résultat |
|---|---|---|
| Backend | Compilation de JbtiEvolution.OraklLearn.API et de ses dépendances | Réussie, aucune erreur |
| Front-end | Vérification syntaxique de content-history.js avec Node.js | Réussie |
| Front-end | Parcours navigateur local avec API simulée : liste, comparaison et restauration | Réussi |
| Front-end | Test isolé du rechargement post-restauration par `loadBook` et `loadExam` : absence de cache, reconstruction de l’écran, acceptation de la version attendue et rejet d’une version différente | Réussi |
| Front-end | Dialogue intégré du livre : deux confirmations obligatoires lorsque l’éditeur est modifié, bouton désactivé avant les coches et annulation sans restauration | Réussi |
| Front-end | Même dialogue et même progression bloquante partagés par les éditeurs de livre et d’examen | Couvert par le composant commun |
| Front-end | Contrôle visuel du panneau et de sa mise en page | Réussi |
| Dépôt | Vérification des espaces et marqueurs de conflit avec git diff --check | Réussie |

L’intégration contre un compte Azure Blob réel n’a pas été exécutée afin de ne pas créer ou restaurer de contenu utilisateur pendant la validation locale.

## Critères d’acceptation couverts

| Critère | État |
|---|---|
| Une sauvegarde validée conserve la version remplacée | Couvert |
| Une sauvegarde refusée pour validation ou version ne crée aucun instantané | Couvert |
| Une restauration ne peut pas écraser une version devenue plus récente | Couvert par expectedVersion et HTTP 409 |
| Une restauration produit une nouvelle version | Couvert |
| L’écran affiche les données et la version produites par la restauration | Couvert par le rechargement régulier avec version attendue |
| Aucune alerte native n’est affichée pendant une restauration | Couvert par la boîte de confirmation intégrée |
| Les interactions sont bloquées jusqu’à l’affichage de la version restaurée | Couvert par la progression bloquante partagée |
| Les versions historiques demeurent immuables | Couvert par overwrite=false |
| Les différences sont présentées sans JSON brut | Couvert |
| La suppression d’un contenu couvre aussi son historique | Couvert par le préfixe de stockage |

## Évolutions possibles

1. Ajouter une politique de rétention configurable.
2. Versionner les médias ou conserver leurs empreintes.
3. Comparer deux versions choisies depuis l’interface.
4. Ajouter une écriture conditionnelle ETag du document courant.
5. Ajouter étiquettes, commentaires et décisions d’approbation.
