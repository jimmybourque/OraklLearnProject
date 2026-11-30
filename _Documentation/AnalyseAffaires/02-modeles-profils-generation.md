# 02 — Modèles de génération et guides éditoriaux réutilisables

## Proposition

Permettre aux utilisateurs et aux administrateurs d’enregistrer des modèles de génération réutilisables : public cible, langue, ton, longueur, structure, apparence, options audio et image, règles d’examen et guide éditorial.

## Constat dans l’existant

Les écrans de génération utilisent déjà des objets de configuration riches et conservent plusieurs choix dans le stockage local du navigateur. Les paramètres de modèles et les politiques de contenu existent côté serveur, mais ils sont administratifs et ne représentent pas des recettes éditoriales nommées. La documentation précise aussi qu’une seule apparence par défaut est actuellement exposée.

Les composants concernés se trouvent principalement dans :

- [API/wwwroot/generator](../../JbtiEvolution.OraklLearn.API/wwwroot/generator)
- [Types/Configuring](../../JbtiEvolution.OraklLearn.Types/Configuring)
- [BookGeneratorController.cs](../../JbtiEvolution.OraklLearn.API/Controllers/BookGeneratorController.cs)
- [ExamGeneratorController.cs](../../JbtiEvolution.OraklLearn.API/Controllers/ExamGeneratorController.cs)

## Valeur d’affaires

- Réduire le temps de préparation d’une génération répétitive.
- Normaliser le ton et l’identité visuelle d’une organisation.
- Diminuer les erreurs de configuration.
- Faciliter l’adoption par des utilisateurs moins techniques.
- Permettre de comparer les coûts de recettes standardisées.

## Produit minimal viable

1. Créer, modifier, dupliquer et supprimer un modèle personnel.
2. Appliquer un modèle dans le générateur de livres ou d’examens.
3. Afficher clairement les valeurs venant du modèle et les surcharges de la demande.
4. Importer une fois les préférences présentes dans le stockage local.
5. Permettre à un administrateur de définir un modèle tenant par défaut.
6. Versionner le schéma du modèle afin de migrer les paramètres lors des évolutions.

## Modèle proposé

GenerationPreset contiendrait :

- Id, Name, Description, Kind et SchemaVersion.
- Scope : Personal ou Tenant.
- OwnerIdentity et dates de création ou modification.
- BookSettings ou ExamSettings.
- StyleGuide : ton, vocabulaire préféré, termes interdits et consignes d’accessibilité.
- AppearanceId et options de médias.
- IsDefault et IsArchived.

Les secrets, clés d’API, noms de déploiement et politiques financières ne doivent jamais être copiés dans un modèle.

## Intégration proposée

| Couche | Modification |
|---|---|
| Types | Ajouter les contrats GenerationPreset et GenerationPresetSummary |
| API | Ajouter GenerationPresetsController |
| Stockage | Documents dédiés sous profiles/{identity}/presets, protégés par ETag |
| Portail | Sélecteur de modèle au début des générateurs et écran de gestion dans Paramètres |
| AdminAPI | Gestion du modèle tenant par défaut et des champs verrouillés |
| Générateur | Résoudre le modèle côté API avant de créer la transaction afin de figer les paramètres exécutés |

Routes proposées :

| Méthode | Route |
|---|---|
| GET | /GenerationPresets?kind=book |
| POST | /GenerationPresets |
| PUT | /GenerationPresets/{id} |
| POST | /GenerationPresets/{id}/clone |
| DELETE | /GenerationPresets/{id} |

La transaction de génération devrait conserver PresetId, PresetVersion et la configuration résolue. Un changement ultérieur du modèle ne modifierait donc jamais une transaction déjà lancée.

## Livraison progressive

| Phase | Contenu |
|---|---|
| 1 | Modèles personnels et migration du stockage local |
| 2 | Modèle tenant par défaut, apparences sélectionnables et champs verrouillés |
| 3 | Bibliothèque de modèles partagés et statistiques coût/qualité par modèle |

## Critères d’acceptation

- Le même modèle produit la même configuration de transaction depuis deux appareils.
- Un modèle modifié n’altère pas les travaux déjà soumis.
- Les champs interdits par une politique administrative ne peuvent pas être surchargés.
- Un modèle devenu incompatible est migré ou refusé avec un message explicite.
- L’utilisateur peut revenir aux valeurs système sans supprimer ses modèles.

## Faisabilité

Effort estimatif : moyen. La fonction réutilise les objets de configuration, l’identité de profil, Blob Storage et les contrôles ETag. Elle ne demande aucun changement au protocole Service Bus si la configuration résolue continue d’être placée dans la transaction existante.

Priorité recommandée : P1.
