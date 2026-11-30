# 08 — Export EPUB 3 et paquet de formation LMS

## Proposition

Ajouter un export EPUB 3 accessible pour les liseuses, puis un paquet LMS standard contenant le livre et ses examens.

## Constat dans l’existant

La génération produit déjà du HTML, du Markdown et un PDF. Les projets [Renderers.Html](../../JbtiEvolution.OraklLearn.Renderers.Html), [Renderers.Markdown](../../JbtiEvolution.OraklLearn.Renderers.Markdown) et [Renderers.Pdf](../../JbtiEvolution.OraklLearn.Renderers.Pdf) démontrent une séparation par format. Le modèle Book contient déjà table des matières, chapitres, images, audio, références et questions.

Cette architecture permet d’ajouter un format sans modifier le cœur de génération.

## Valeur d’affaires

- Distribuer les livres sur liseuses et appareils mobiles hors ligne.
- Répondre aux besoins d’accessibilité et de formation autonome.
- Intégrer le contenu produit aux plateformes de formation des organisations.
- Augmenter la durée de vie des contenus sans imposer le portail Web.

## Produit minimal viable : EPUB 3

1. Créer le projet JbtiEvolution.OraklLearn.Renderers.Epub.
2. Générer un fichier EPUB 3 contenant couverture, navigation, chapitres XHTML, styles, images, références et métadonnées.
3. Intégrer l’audio lorsque la taille et les droits le permettent.
4. Transformer le quiz en autoévaluation locale non suivie.
5. Valider automatiquement le paquet avec epubcheck durant le traitement.
6. Ajouter le téléchargement dans la collection et le lecteur.

L’EPUB doit embarquer ses ressources. Les SAS temporaires de Blob Storage ne doivent pas apparaître dans le fichier final.

## Extension LMS

Dans un second incrément, créer JbtiEvolution.OraklLearn.Renderers.Scorm :

- paquet ZIP avec imsmanifest.xml.
- version HTML du livre et des examens.
- adaptateur JavaScript SCORM 1.2 en premier lieu.
- remontée du démarrage, de la progression, de la complétion et du score.
- identifiant stable du contenu et version exportée.

Une extension xAPI peut suivre lorsque le besoin d’analytique hors LMS est confirmé.

## Intégration proposée

| Couche | Modification |
|---|---|
| Rendu | Nouvelles implémentations de IBookRenderable et IExamRenderable |
| Generator | Ajouter le rendu configuré après validation du contenu |
| Types | ExportArtifact, ExportFormat, état et rapport de validation |
| API | Routes de demande, état et téléchargement d’export |
| Blob | Conserver les paquets sous l’identifiant du contenu et sa version |
| Portail | Menu Exporter avec format, taille estimée et compatibilité |

Routes proposées :

| Méthode | Route |
|---|---|
| POST | /Collection/book/{bid}/exports |
| GET | /Collection/book/{bid}/exports |
| GET | /Collection/book/{bid}/exports/{exportId} |
| POST | /Collection/exam/{eid}/exports |

L’export est asynchrone afin de ne pas bloquer l’API et de pouvoir intégrer des médias volumineux. Il peut apparaître dans le centre de travaux de la suggestion 03.

## Règles de gestion

- Un export est lié à une version précise; une modification le marque comme ancien sans le supprimer.
- Un contenu lié depuis le catalogue respecte les droits d’export du propriétaire.
- Le paquet ne contient aucune clé, URI privée ou SAS expirant.
- Les images possèdent un texte alternatif et la structure de titres reste logique.
- Le rapport signale les médias exclus pour taille ou incompatibilité.

## Livraison progressive

| Phase | Contenu |
|---|---|
| 1 | EPUB 3 texte, images, navigation et accessibilité |
| 2 | Audio, quiz local et validation avancée |
| 3 | SCORM 1.2, puis décision sur SCORM 2004 ou xAPI |

## Critères d’acceptation

- Le fichier passe la validation epubcheck convenue.
- Le livre s’ouvre hors ligne dans au moins deux moteurs EPUB de référence.
- Aucun lien interne ne dépend d’un SAS expirant.
- La version du contenu exporté est visible dans ses métadonnées.
- Le LMS reçoit correctement complétion et score dans le paquet SCORM.

## Faisabilité

Effort estimatif : moyen pour EPUB, élevé pour SCORM avec matrice de compatibilité LMS. Les abstractions de rendu et le HTML existant rendent l’EPUB particulièrement accessible.

Priorité recommandée : P2.
