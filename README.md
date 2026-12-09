# Complice

Le complice des entrepreneurs pour valider la conformité de leurs documents.

## Vision

Aider les entrepreneurs à vérifier que leurs documents respectent la législation applicable, avec une approche simple, humaine et proche des gens.

## Applications prévues

| Application | Législation | Statut |
|---|---|---|
| Complice Québec | Lois et règlements du Québec | Collecte d'idées |
| Complice Ontario | Lois et règlements de l'Ontario | Collecte d'idées |

Chaque application web est spécifique à sa législation. Toutes partagent une même base de données SQL Server.

## Structure (prévue)

```
apps/quebec/     application web — législation du Québec
apps/ontario/    application web — législation de l'Ontario
database/        schéma SQL Server partagé
docs/            analyses et documents de planification (BMAD)
```

## Méthode

Le projet est mené avec la méthode [BMAD](https://docs.bmad-method.org) (analyse → planification → architecture → développement).
