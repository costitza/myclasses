import Text.XHtml (form)
class Collection c where
    empty :: c key value
    singleton :: key -> value -> c key value
    insert 
        :: Ord key
        => key -> value -> c key value -> c key value
    clookup :: Ord key => key -> c key value -> Maybe value
    delete :: Ord key => key -> c key value -> c key value
    keys :: c key value -> [key]
    values :: c key value -> [value]
    toList :: c key value -> [(key, value)]
    fromList :: Ord key => [(key,value)] -> c key value

    keys lst = map fst (toList lst)
    values lst = map snd (toList lst)

    fromList [] = empty
    fromList ((key, value) : xs) = insert key value (fromList xs)


newtype PairList k v = PairList { getPairList :: [(k, v)] }

instance Collection PairList where
    empty = PairList []
    singleton k v = PairList [(k, v)]

    insert k v (PairList xs) = PairList ((k, v) : filter (\(nk, nv) -> nk /= k) xs)

    clookup k (PairList xs) = lookup k xs

    delete k (PairList lst) = PairList (filter (\(nk, nv) -> nk /= k) lst)
    toList (PairList lst) = lst




data SearchTree key value
    = Empty
    | BNode
        (SearchTree key value) -- elemente cu cheia mai mica
        key -- cheia elementului
        (Maybe value) -- valoarea elementului
        (SearchTree key value) -- elemente cu cheia mai mare

instance Collection SearchTree where
    empty = Empty

    singleton k v = BNode Empty k (Just v) Empty

    insert k v Empty = BNode Empty k (Just v) Empty
    insert k v (BNode st ck val dr) 
        | k == ck = BNode st ck (Just v) dr 
        | k > ck = BNode st ck val (insert k v dr)
        | otherwise = BNode (insert k v st) ck val dr

    clookup _ Empty = Nothing
    clookup k (BNode st ck val dr)
        | k == ck   = val
        | k < ck    = clookup k st
        | otherwise = clookup k dr

    delete _ Empty = Empty
    delete k (BNode st ck val dr)
        | k == ck   = BNode st ck Nothing dr
        | k < ck    = BNode (delete k st) ck val dr
        | otherwise = BNode st ck val (delete k dr)

    toList Empty = []
    toList (BNode st ck (Just v) dr) = toList st ++ [(ck, v)] ++ toList dr
    toList (BNode st _ Nothing dr)   = toList st ++ toList dr



balance :: SearchTree key value -> SearchTree key value
balance arb = balance (toList arb) where
    balance [] = Empty
    balance lst = 
        let mid = length lst `div` 2
            (leftList, (k, v) : rightList) = splitAt mid lst
        in BNode (balance leftList) k (Just v) (balance rightList)

