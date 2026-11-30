# Analyse du risque ImageSharp dans la génération de PDF

## Résumé

ImageSharp est utilisé indirectement par `PdfSharpCore`, le composant chargé de produire les PDF dans la solution. Il sert au décodage et au rendu d'images intégrées aux documents PDF.

La version actuellement compatible avec la solution est signalée par l'audit NuGet pour plusieurs vulnérabilités. Le risque est réel lorsqu'une personne non fiable peut fournir une image, une adresse d'image ou un contenu de livre qui référence une image.

## Où les images sont utilisées

Le projet `JbtiEvolution.OraklLearn.Renderers.Pdf` utilise `PdfSharpCore` pour générer les PDF. Des images sont chargées pour :

- la couverture du livre ;
- les images d'en-tête de chapitre ;
- le logo ;
- les images intégrées au contenu.

Les couvertures, logos et images de chapitres sont lus depuis le stockage configuré. Les images intégrées peuvent provenir d'une adresse HTTPS, téléchargée puis décodée au moment de la génération du PDF.

## Exposition possible

Le risque dépend de l'origine des images.

- **Risque faible** : seuls des administrateurs de confiance téléversent les images et contrôlent le contenu des livres.
- **Risque élevé** : des auteurs, utilisateurs d'API ou contenus importés peuvent téléverser une image ou fournir une adresse d'image qui sera intégrée à un PDF.

Dans le second cas, une image spécialement construite peut être traitée par ImageSharp pendant la génération du PDF.

## Conséquences plausibles

Les avis de sécurité concernent notamment l'analyse de profils ICC et certains formats TIFF/BigTIFF. Les effets les plus plausibles dans cette solution sont :

- consommation excessive de mémoire ;
- blocage d'un processus de génération ;
- arrêt ou indisponibilité temporaire du service de génération de PDF.

Les vulnérabilités connues ne suffisent pas, à elles seules, à conclure à une exécution de code à distance dans cette application. Elles doivent toutefois être traitées comme un risque de déni de service lorsque des images non fiables sont acceptées.

## Mesures recommandées

1. Accepter uniquement les formats nécessaires, idéalement PNG, JPEG et WebP.
2. Refuser TIFF et BigTIFF avant le traitement par le moteur PDF.
3. Limiter la taille téléchargée des images distantes.
4. Vérifier les dimensions et le nombre total de pixels avant le rendu.
5. Limiter les hôtes autorisés pour les URL d'images, ou préférer les images déjà stockées dans le stockage applicatif.
6. Exécuter la génération de PDF avec des limites de temps et de mémoire afin qu'un document défaillant ne bloque pas le service principal.
7. Planifier le remplacement de `PdfSharpCore` ou l'adoption d'une version ImageSharp corrigée compatible avec les conditions de licence applicables.

## État actuel

La solution cible .NET 10 et compile correctement. L'audit NuGet continue toutefois de signaler ImageSharp 3.1.12, utilisé par le moteur de rendu PDF. Les versions corrigées à partir de 3.2.0 nécessitent une configuration de licence Six Labors, absente du projet.

## Références

- [Avis GitHub : analyse de profil ICC](https://github.com/advisories/GHSA-gwg2-r3hj-4w44)
- [Avis GitHub : boucle BigTIFF](https://github.com/advisories/GHSA-wmxv-xphr-5c9g)
- [Avis GitHub : écriture hors limites TIFF CCITT T4](https://github.com/advisories/GHSA-j9gm-c75j-xc9q)
- [Avis GitHub : écriture hors limites TIFF CCITT T6](https://github.com/advisories/GHSA-jjfr-hcj7-qf5w)
