# Routes per level (levels 1-150)

Every level has a best stored solution (used by the Hint button) and a move limit of that solution + spare moves:

| Levels | Spare moves |
|---|---|
| 1-30 | +5 (Level 19 keeps its older +6) |
| 31-60 | +4 |
| 61-90 | +3 |
| 91-150 | +4 |

`harness ways 1 150 2` finds, for each level, the stored route plus alternative routes and re-plays every one from the start to prove it is legal and wins inside the limit. All 150 levels have at least 3 verified winning routes. 'Reordered' routes play the same moves in another order; 'different moves' routes diverge from the stored route and finish with a different set of moves (found by the solver for 126 levels).

| Level | Best solution | Move limit | Routes verified | Route with different moves |
|---|---|---|---|---|
| 1 | 3 | 8 | 3+ | yes (from step 1) |
| 2 | 4 | 9 | 3+ | yes (from step 1) |
| 3 | 3 | 8 | 3+ | yes (from step 1) |
| 4 | 4 | 9 | 3+ | reorders only |
| 5 | 5 | 10 | 3+ | yes (from step 1) |
| 6 | 6 | 11 | 3+ | reorders only |
| 7 | 11 | 16 | 3+ | yes (from step 1) |
| 8 | 13 | 18 | 3+ | yes (from step 1) |
| 9 | 8 | 13 | 3+ | yes (from step 1) |
| 10 | 20 | 25 | 3+ | reorders only |
| 11 | 14 | 19 | 3+ | yes (from step 1) |
| 12 | 15 | 20 | 3+ | yes (from step 1) |
| 13 | 16 | 21 | 3+ | yes (from step 1) |
| 14 | 19 | 24 | 3+ | yes (from step 1) |
| 15 | 17 | 22 | 3+ | yes (from step 1) |
| 16 | 12 | 17 | 3+ | yes (from step 1) |
| 17 | 16 | 21 | 3+ | yes (from step 1) |
| 18 | 18 | 23 | 3+ | yes (from step 1) |
| 19 | 22 | 28 | 3+ | yes (from step 1) |
| 20 | 17 | 22 | 3+ | yes (from step 1) |
| 21 | 9 | 14 | 3+ | yes (from step 1) |
| 22 | 8 | 13 | 3+ | yes (from step 1) |
| 23 | 10 | 15 | 3+ | yes (from step 1) |
| 24 | 9 | 14 | 3+ | yes (from step 1) |
| 25 | 11 | 16 | 3+ | yes (from step 1) |
| 26 | 4 | 9 | 3+ | yes (from step 1) |
| 27 | 10 | 15 | 3+ | yes (from step 1) |
| 28 | 13 | 18 | 3+ | reorders only |
| 29 | 11 | 16 | 3+ | yes (from step 1) |
| 30 | 16 | 21 | 3+ | yes (from step 1) |
| 31 | 8 | 12 | 3+ | yes (from step 1) |
| 32 | 8 | 12 | 3+ | yes (from step 1) |
| 33 | 9 | 13 | 3+ | yes (from step 1) |
| 34 | 10 | 14 | 3+ | yes (from step 1) |
| 35 | 12 | 16 | 3+ | yes (from step 1) |
| 36 | 4 | 8 | 3+ | yes (from step 2) |
| 37 | 9 | 13 | 3+ | reorders only |
| 38 | 11 | 15 | 3+ | yes (from step 1) |
| 39 | 13 | 17 | 3+ | yes (from step 1) |
| 40 | 16 | 20 | 3+ | yes (from step 1) |
| 41 | 9 | 13 | 3+ | yes (from step 1) |
| 42 | 8 | 12 | 3+ | yes (from step 1) |
| 43 | 14 | 18 | 3+ | yes (from step 1) |
| 44 | 13 | 17 | 3+ | yes (from step 1) |
| 45 | 13 | 17 | 3+ | yes (from step 1) |
| 46 | 9 | 13 | 3+ | yes (from step 1) |
| 47 | 13 | 17 | 3+ | yes (from step 1) |
| 48 | 15 | 19 | 3+ | yes (from step 1) |
| 49 | 14 | 18 | 3+ | yes (from step 1) |
| 50 | 16 | 20 | 3+ | yes (from step 1) |
| 51 | 10 | 14 | 3+ | yes (from step 1) |
| 52 | 8 | 12 | 3+ | yes (from step 1) |
| 53 | 12 | 16 | 3+ | yes (from step 1) |
| 54 | 11 | 15 | 3+ | yes (from step 1) |
| 55 | 17 | 21 | 3+ | yes (from step 1) |
| 56 | 9 | 13 | 3+ | yes (from step 1) |
| 57 | 10 | 14 | 3+ | yes (from step 1) |
| 58 | 13 | 17 | 3+ | yes (from step 1) |
| 59 | 15 | 19 | 3+ | yes (from step 1) |
| 60 | 17 | 21 | 3+ | yes (from step 1) |
| 61 | 17 | 20 | 3+ | yes (from step 1) |
| 62 | 16 | 19 | 3+ | yes (from step 1) |
| 63 | 16 | 19 | 3+ | yes (from step 1) |
| 64 | 17 | 20 | 3+ | yes (from step 1) |
| 65 | 19 | 22 | 3+ | reorders only |
| 66 | 13 | 16 | 3+ | yes (from step 1) |
| 67 | 17 | 20 | 3+ | yes (from step 1) |
| 68 | 18 | 21 | 3+ | yes (from step 1) |
| 69 | 22 | 25 | 3+ | yes (from step 1) |
| 70 | 27 | 30 | 3+ | yes (from step 1) |
| 71 | 19 | 22 | 3+ | yes (from step 1) |
| 72 | 24 | 27 | 3+ | yes (from step 1) |
| 73 | 21 | 24 | 3+ | reorders only |
| 74 | 26 | 29 | 3+ | yes (from step 1) |
| 75 | 27 | 30 | 3+ | yes (from step 1) |
| 76 | 25 | 28 | 3+ | yes (from step 1) |
| 77 | 22 | 25 | 3+ | yes (from step 1) |
| 78 | 28 | 31 | 3+ | yes (from step 1) |
| 79 | 24 | 27 | 3+ | reorders only |
| 80 | 26 | 29 | 3+ | reorders only |
| 81 | 24 | 27 | 3+ | yes (from step 1) |
| 82 | 17 | 20 | 3+ | yes (from step 1) |
| 83 | 18 | 21 | 3+ | reorders only |
| 84 | 31 | 34 | 3+ | yes (from step 1) |
| 85 | 29 | 32 | 3+ | reorders only |
| 86 | 19 | 22 | 3+ | yes (from step 1) |
| 87 | 31 | 34 | 3+ | yes (from step 1) |
| 88 | 26 | 29 | 3+ | reorders only |
| 89 | 25 | 28 | 3+ | yes (from step 1) |
| 90 | 32 | 35 | 3+ | yes (from step 1) |
| 91 | 23 | 27 | 3+ | yes (from step 1) |
| 92 | 21 | 25 | 3+ | yes (from step 1) |
| 93 | 23 | 27 | 3+ | yes (from step 1) |
| 94 | 30 | 34 | 3+ | yes (from step 1) |
| 95 | 29 | 33 | 3+ | reorders only |
| 96 | 23 | 27 | 3+ | yes (from step 1) |
| 97 | 31 | 35 | 3+ | yes (from step 1) |
| 98 | 31 | 35 | 3+ | yes (from step 1) |
| 99 | 29 | 33 | 3+ | yes (from step 1) |
| 100 | 24 | 28 | 3+ | yes (from step 1) |
| 101 | 26 | 30 | 3+ | yes (from step 1) |
| 102 | 38 | 42 | 3+ | yes (from step 1) |
| 103 | 33 | 37 | 3+ | yes (from step 1) |
| 104 | 24 | 28 | 3+ | yes (from step 1) |
| 105 | 28 | 32 | 3+ | yes (from step 1) |
| 106 | 38 | 42 | 3+ | yes (from step 1) |
| 107 | 36 | 40 | 3+ | reorders only |
| 108 | 29 | 33 | 3+ | reorders only |
| 109 | 30 | 34 | 3+ | yes (from step 1) |
| 110 | 28 | 32 | 3+ | yes (from step 1) |
| 111 | 31 | 35 | 3+ | yes (from step 1) |
| 112 | 35 | 39 | 3+ | yes (from step 1) |
| 113 | 38 | 42 | 3+ | yes (from step 1) |
| 114 | 26 | 30 | 3+ | yes (from step 1) |
| 115 | 31 | 35 | 3+ | yes (from step 1) |
| 116 | 34 | 38 | 3+ | yes (from step 1) |
| 117 | 40 | 44 | 3+ | yes (from step 1) |
| 118 | 29 | 33 | 3+ | yes (from step 1) |
| 119 | 29 | 33 | 3+ | yes (from step 1) |
| 120 | 35 | 39 | 3+ | reorders only |
| 121 | 42 | 46 | 3+ | yes (from step 1) |
| 122 | 29 | 33 | 3+ | yes (from step 1) |
| 123 | 44 | 48 | 3+ | yes (from step 1) |
| 124 | 31 | 35 | 3+ | yes (from step 1) |
| 125 | 35 | 39 | 3+ | yes (from step 1) |
| 126 | 45 | 49 | 3+ | yes (from step 1) |
| 127 | 44 | 48 | 3+ | reorders only |
| 128 | 36 | 40 | 3+ | yes (from step 1) |
| 129 | 42 | 46 | 3+ | yes (from step 1) |
| 130 | 34 | 38 | 3+ | reorders only |
| 131 | 56 | 60 | 3+ | yes (from step 1) |
| 132 | 69 | 73 | 3+ | reorders only |
| 133 | 78 | 82 | 3+ | yes (from step 1) |
| 134 | 55 | 59 | 3+ | yes (from step 1) |
| 135 | 53 | 57 | 3+ | yes (from step 1) |
| 136 | 61 | 65 | 3+ | yes (from step 1) |
| 137 | 57 | 61 | 3+ | yes (from step 1) |
| 138 | 46 | 50 | 3+ | reorders only |
| 139 | 51 | 55 | 3+ | yes (from step 1) |
| 140 | 48 | 52 | 3+ | yes (from step 1) |
| 141 | 57 | 61 | 3+ | reorders only |
| 142 | 49 | 53 | 3+ | yes (from step 1) |
| 143 | 52 | 56 | 3+ | yes (from step 1) |
| 144 | 62 | 66 | 3+ | yes (from step 1) |
| 145 | 47 | 51 | 3+ | yes (from step 1) |
| 146 | 66 | 70 | 3+ | yes (from step 1) |
| 147 | 57 | 61 | 3+ | reorders only |
| 148 | 49 | 53 | 3+ | reorders only |
| 149 | 55 | 59 | 3+ | reorders only |
| 150 | 52 | 56 | 3+ | yes (from step 1) |
