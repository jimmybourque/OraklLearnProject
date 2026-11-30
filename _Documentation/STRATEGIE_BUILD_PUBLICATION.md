# Stratégie de build et de publication

Ce document définit une convention unique pour publier le code source, les
binaires téléchargeables et les images Docker de OraklLearn. Elle couvre deux
canaux : **dev** (validation continue) et **stable** (release approuvée).

## Objectifs

- Chaque artefact publié possède un identifiant immuable et traçable à un seul
  commit Git.
- Le même identifiant est appliqué à `ol`, aux images Docker et au
  manifest de déploiement.
- Un environnement est redéployable ou restaurable sans reconstruire les
  sources.
- Aucun déploiement stable ne dépend du tag mutable `latest`.

## Modèle de canaux Git

| Canal | Référence Git | Usage | Publication |
| --- | --- | --- | --- |
| `dev` | chaque commit fusionné dans `main` | intégration, test et validation | images Docker Hub `dev-*`, binaires pré-release GitHub |
| `stable` | tag signé `vX.Y.Z` sur un commit validé | production et distribution | images Docker Hub `X.Y.Z`, GitHub Release avec binaires |
| fonctionnalité | `feature/*` | développement isolé | tests seulement; pas de publication publique par défaut |

`main` doit toujours être publiable. Une release stable ne reconstruit pas un
commit choisi au hasard : elle est créée à partir d'un commit de `main` déjà
validé par le canal `dev`.

## Identifiants de version

La version produit est définie par le tag Git :

```text
v1.4.0  ->  1.4.0
```

Chaque build reçoit aussi un Build ID. Il associe la version, le canal, le
numéro d'exécution CI et le SHA Git court :

```text
1.4.1-dev.42-g8f3a12c
1.4.0
```

La release stable utilise exactement `1.4.0`; son SHA complet reste inscrit
dans les métadonnées. Un build dev ne doit jamais écraser une image existante.

Variables calculées par la CI :

```text
PRODUCT_VERSION = 1.4.0 ou 1.4.1
BUILD_ID        = 1.4.1-dev.<run>-g<sha>
GIT_SHA         = SHA complet du commit
```

## Artefacts à publier

| Artefact | Dev | Stable | Identifiant |
| --- | --- | --- | --- |
| Code source | branche `main` | tag `vX.Y.Z` et GitHub Release | SHA / tag |
| `ol` Windows | pré-release optionnelle | asset GitHub Release | Build ID |
| Images des services | Docker Hub | Docker Hub | Build ID ou `X.Y.Z` |
| Manifest de build | artefact CI | asset GitHub Release | Build ID + SHA |
| SBOM et checksums | artefact CI | assets GitHub Release | SHA-256 |

Les archives de source sont automatiquement offertes par GitHub pour chaque
tag. La release ajoute les binaires réellement prêts à télécharger, les
checksums et le manifest afin de fournir une provenance complète.

## Marquage Docker

Chaque image doit recevoir trois étiquettes :

```text
<dockerhub-org>/orakllearn-api:1.4.1-dev.42-g8f3a12c
<dockerhub-org>/orakllearn-api:dev
<dockerhub-org>/orakllearn-api:1.4.0
```

Règles :

- Le tag portant le Build ID est immuable et est le seul tag accepté dans un
  fichier Compose de déploiement.
- `dev` est un alias renouvelable vers le dernier build dev validé; il est
  réservé aux essais manuels.
- `latest` est facultatif, pointe seulement vers la dernière stable et ne sert
  jamais à un déploiement automatisé.
- La CI inscrit aussi les labels OCI `org.opencontainers.image.version`,
  `org.opencontainers.image.revision` et `org.opencontainers.image.source`.
- Après validation, enregistrer le digest (`sha256:...`) dans le manifest.
  Pour une reproductibilité maximale, les déploiements stables peuvent référer
  le digest plutôt que le tag.

## Pipeline dev

Déclencheur : push vers `main`.

1. Restaurer les dépendances, compiler la solution et exécuter les tests.
2. Déterminer `BUILD_ID` à partir du dernier tag, du numéro CI et du SHA.
3. Publier `ol` en binaire autonome Windows (`win-x64`) et, si requis,
   Linux (`linux-x64`).
4. Construire chaque image Docker sans secrets dans le contexte de build.
5. Scanner les dépendances et images, produire un SBOM et les checksums.
6. Pousser les images immuables sur Docker Hub avec le Build ID.
7. Produire `build-manifest.json` et conserver binaires, manifest, SBOM et
   checksums comme artefacts CI.
8. Optionnel : créer une GitHub pre-release, uniquement si les binaires dev
   doivent être téléchargeables publiquement.

Le pipeline échoue avant toute publication si les tests ou scans obligatoires
échouent.

## Pipeline stable

Déclencheur : création et poussée d'un tag `vX.Y.Z`.

1. Vérifier que le tag respecte `vMAJEUR.MINEUR.CORRECTIF` et pointe sur un
   commit déjà validé dans `main`.
2. Recompiler, tester et produire les mêmes artefacts, avec la version `X.Y.Z`.
3. Publier les images Docker Hub `X.Y.Z`; ne jamais remplacer un tag existant.
4. Créer une GitHub Release non-préversion avec les archives de `ol`,
   `SHA256SUMS.txt`, le SBOM et `build-manifest.json`.
5. Attacher les notes de version et approuver manuellement la promotion vers
   production.
6. Déployer le Build ID/digest exact retenu; consigner le résultat dans le
   manifest de l'environnement.

## Rôle de ol

`ol` ne crée pas les versions de build et ne publie pas les images
officielles. Ces responsabilités restent dans la CI afin que les artefacts
soient reproductibles et contrôlés.

Le CLI sélectionne et applique une version déjà publiée :

```powershell
.\ol.exe -artifacts production -image-version 1.4.0
```

Avant de générer `docker-compose.yml`, il doit :

1. refuser `latest` pour `staging` et `production`;
2. vérifier que toutes les images attendues existent avec cette version;
3. enregistrer le Build ID, les digests et sa propre version dans
   `.generated-config/<environnement>/build-manifest.json`;
4. conserver cette version comme dernière valeur proposée pour cet
   environnement;
5. permettre un retour arrière en fournissant simplement un Build ID précédent.

Un mode local peut construire des images de développement, mais utilise un tag
distinct (`local-YYYYMMDD-HHMMSS-<sha>`) et ne doit jamais publier ni déployer
en production.

## Manifest minimal

```json
{
  "productVersion": "1.4.0",
  "buildId": "1.4.0",
  "gitSha": "8f3a12c...",
  "olVersion": "1.4.0",
  "createdAtUtc": "2026-11-07T15:30:00Z",
  "images": {
    "api": "docker.io/<dockerhub-org>/orakllearn-api@sha256:<digest>",
    "catalog": "docker.io/<dockerhub-org>/orakllearn-catalog@sha256:<digest>"
  }
}
```

## Configuration des secrets CI

Configurer dans les secrets GitHub Actions, jamais dans Git :

- `DOCKERHUB_USERNAME`
- `DOCKERHUB_TOKEN` (jeton à droits minimaux, pas le mot de passe)
- identifiants de signature si les binaires ou tags sont signés

Les variables non secrètes, comme le nom de l'organisation Docker Hub et les
noms d'images, peuvent être versionnées dans un fichier de configuration CI.

## Plan d'implantation

1. Ajouter une action CI `build-dev.yml` pour `main` : tests, Build ID, images
   Docker Hub et artefacts téléchargeables.
2. Ajouter une action `release.yml` déclenchée par `v*` : images stables et
   GitHub Release.
3. Ajouter `--version` à `ol` et injecter `Build ID`/SHA durant le
   build .NET.
4. Ajouter `-image-version` et le manifest de déploiement à `ol`.
5. Faire de la version explicite une condition obligatoire pour production.
6. Documenter la promotion, le rollback et la conservation des artefacts.

## Contrôles de réussite

- Un opérateur peut partir d'une image déployée et retrouver son commit Git,
  le binaire `ol` et le workflow CI qui l'ont produite.
- Une version stable peut être restaurée sans compilation.
- Une image dev ne peut pas écraser une image stable.
- Un déploiement ne dépend ni de `latest` ni de fichiers produits sur un poste
  non contrôlé.
