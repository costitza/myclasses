set.seed(1)

# 1
F1 <- function(x) (12 * x - x^3) / 16
uniroot(function(x) F1(x) - 0.5, c(0, 2))$root
# 0.6946

# 2
x <- asin(2 * runif(1e5) - 1)                             
# X = F^{-1}(U)

hist(x, breaks = 50, freq = FALSE, main = "Ex. 2")
curve(0.5 * cos(x), -pi/2, pi/2, add = TRUE, col = "red", lwd = 2)

var(x)                                                    
# simulare, ~0.467
f2  <- function(x) 0.5 * cos(x)
EX  <- integrate(function(x) x   * f2(x), -pi/2, pi/2)$value
EX2 <- integrate(function(x) x^2 * f2(x), -pi/2, pi/2)$value
EX2 - EX^2                                                
# integrare, 0.4674

# 6
1 - pexp(60, 1/20)                                        
# 0.0498
qexp(0.5, 1/20)                                           
# 13.86
(1 - pexp(50, 1/20)) / (1 - pexp(30, 1/20))               
# 0.368
1 - pgamma(60, shape = 3, rate = 1/20)                    
# 0.423

# 7
1 - pnorm(15, 12, 2)                                      
# 0.0668
pnorm(13, 12, 2) - pnorm(10, 12, 2)                       
# 0.5328
qnorm(0.9, 12, 2)                                         
# 14.56
qnorm(0.999, 12, 2)                                       
# 18.18

# 8
x <- rexp(1e5, rate = 1/4)
mean(x[x > 3] > 5); mean(x > 2)        
(1 - pexp(5, 1/4)) / (1 - pexp(3, 1/4)); 1 - pexp(2, 1/4) 
# exact: 0.607, 0.607

y <- rgamma(1e5, shape = 2, rate = 1/2)
mean(y[y > 3] > 5); mean(y > 2)                       
(1 - pgamma(5, 2, 1/2)) / (1 - pgamma(3, 2, 1/2))         
# exact: 0.515
1 - pgamma(2, 2, 1/2)                                     
# exact: 0.736
