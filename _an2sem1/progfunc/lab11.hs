import GHC.Generics (Par1)
import Distribution.Simple.Build.Inputs (LocalBuildInfo)
import Data.ByteString.Builder.Extra (Next(More))


newtype Identity a = Identity a
data Pair a = Pair a a
data Constant a b = Constant b
data Two a b = Two a b
data Three a b c = Three a b c
data Three' a b = Three' a b b
data Four a b c d = Four a b c d
data Four'' a b = Four'' a a a b
data Quant a b = Finance | Desk a | Bloor b

instance Functor Identity where
    fmap h (Identity a) = Identity (h a)

instance Functor Pair where
    fmap h (Pair a b) = Pair (h a) (h b)


instance Functor (Constant a) where
    fmap h (Constant b) = Constant (h b)


instance Functor (Two a) where
    fmap h (Two a b) = Two a (h b)

instance Functor (Three a b) where
    fmap h (Three a b c) = Three a b (h c)

instance Functor (Four a b c) where
    fmap h (Four a b c d) = Four a b c (h d)

instance Functor (Three' a) where
    fmap h (Three' a b c) = Three' a (h b) (h c)

instance Functor (Four'' a) where
    fmap h (Four'' a b c d) = Four'' a b c (h d)

instance Functor (Quant a) where
    fmap _ Finance = Finance
    fmap _ (Desk a) = Desk a
    fmap h (Bloor b) = Bloor (h b)



data LiftItOut f a = LiftItOut (f a)
data Parappa f g a = DaWrappa (f a) (g a)
data IgnoreOne f g a b = IgnoringSomething (f a) (g b)
data Notorious g o a t = Notorious (g o) (g a) (g t)
data GoatLord a = NoGoat | OneGoat a
    | MoreGoats (GoatLord a) (GoatLord a) (GoatLord a)
data TalkToMe a = Halt | Print String a | Read (String -> a)

instance Functor f => Functor (LiftItOut f) where
    fmap h (LiftItOut ceva) = LiftItOut (fmap h ceva)

instance (Functor f, Functor g) => Functor (Parappa f g) where
    fmap h (DaWrappa x y) = DaWrappa (fmap h x) (fmap h y)

instance Functor g => Functor (IgnoreOne f g a) where
    fmap h (IgnoringSomething x ceva) = IgnoringSomething x (fmap h ceva)

instance Functor g => Functor (Notorious g o a) where
    fmap h (Notorious x y ceva) = Notorious x y (fmap h ceva)

instance Functor GoatLord where
    fmap _ NoGoat = NoGoat
    fmap h (OneGoat a) = OneGoat (h a)
    fmap h (MoreGoats x y z) = MoreGoats (fmap h x) (fmap h y) (fmap h z)

instance Functor TalkToMe where
    fmap _ Halt = Halt
    fmap h (Print s ceva) = Print s (h ceva)
    fmap h (Read ceva) = Read (h . ceva) 