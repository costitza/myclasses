# 1
set.seed(2026)
B <- 1e5

X <- ifelse(sample(0:36, size = B, replace = TRUE) == 1, 35, -1)
c(medie_X = mean(X), sd_X = sd(X))
#   medie_X      sd_X 
# -0.026920  5.839822 

Y <- ifelse(sample(0:36, size = B, replace = TRUE) %in% 1:18, 1, -1)
c(medie_Y = mean(Y), sd_Y = sd(Y))
#   medie_Y      sd_Y 
# -0.027380  0.999630


# 3
B <- 1e5
n <- 1:B

set.seed(1)
x1 <- floor(1 / runif(B))
m1 <- cumsum(x1) / n

set.seed(2)
x2 <- floor(1 / runif(B))
m2 <- cumsum(x2) / n

set.seed(3)
x3 <- floor(1 / runif(B))
m3 <- cumsum(x3) / n

plot(n, m1, type = "l", col = "blue", ylim = c(0, max(m1, m2, m3)),
     xlab = "n", ylab = "Media curenta")
lines(n, m2, col = "red")
lines(n, m3, col = "darkgreen")

# Traiectoriile nu converg catre nicio limita finita (E[X] = +infinit), ci cresc lent in trepte.
# Salturile bruste apar din cauza valorilor extreme generate cand U este foarte aproape de 0.


# 6
set.seed(2026)
B <- 1e5

teoretic <- 8 * (1 - (7/8)^10)

opriri <- replicate(B, length(unique(sample(1:8, size = 10, replace = TRUE))))
simulat <- mean(opriri)

c(teoretic = teoretic, simulat = simulat)
# teoretic  simulat 
# 5.895395 5.895120


# 7
colectioneaza <- function(n, k = n) {
  colectate <- rep(FALSE, n)
  nr_distincte <- 0
  pachete <- 0
  while (nr_distincte < k) {
    pachete <- pachete + 1
    cartonas <- sample.int(n, 1)
    if (!colectate[cartonas]) {
      colectate[cartonas] <- TRUE
      nr_distincte <- nr_distincte + 1
    }
  }
  pachete
}

set.seed(2026)
B <- 1e5

teoretic_1 <- 6 * sum(1 / (6:4))
simulat_1 <- mean(replicate(B, colectioneaza(6, 3)))
c(teoretic = teoretic_1, simulat = simulat_1)
# teoretic  simulat 
# 3.700000 3.700510 

teoretic_2 <- 50 * sum(1 / (50:26))
simulat_2 <- mean(replicate(B, colectioneaza(50, 25)))
c(teoretic = teoretic_2, simulat = simulat_2)
# teoretic  simulat 
# 34.16236 34.16048


# 8
quicksort_comp <- function(x) {
  if (length(x) <= 1) return(0)
  pivot <- x[1]
  rest <- x[-1]
  stanga <- rest[rest < pivot]
  dreapta <- rest[rest > pivot]
  length(rest) + quicksort_comp(stanga) + quicksort_comp(dreapta)
}

set.seed(2026)
B <- 1000
valori_n <- c(50, 100, 200)

rezultate <- sapply(valori_n, function(n) {
  c_sortat <- quicksort_comp(1:n)
  c_aleator_medie <- mean(replicate(B, quicksort_comp(sample(n))))
  c_aleator_teoretic <- 2 * (n + 1) * sum(1 / (1:n)) - 4 * n
  c(n = n,
    sortat = c_sortat,
    aleator_simulat = round(c_aleator_medie, 2),
    aleator_teoretic = round(c_aleator_teoretic, 2),
    raport = round(c_sortat / c_aleator_medie, 2))
})

t(rezultate)
#        n sortat aleator_simulat aleator_teoretic raport
# [1,]  50   1225          258.54           258.92   4.74
# [2,] 100   4950          648.12           647.85   7.64
# [3,] 200  19900         1561.84          1562.98  12.74